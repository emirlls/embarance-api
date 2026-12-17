using System;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Dtos.Documents;
using Embarance.Enums;
using Embarance.Fakes;
using Embarance.Security;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Embarance.Processing;

public class DocumentAnalysisFlowTests : EmbaranceApplicationTestBase
{
    private const string AccidentText = "KAZA TESPİT TUTANAĞI\nKaza Tarihi: 14.11.2026\nAraç plakası: 34 ABC 123\nT.C. Kimlik No: 10000000146";

    private FakeDocumentTextExtractor Extractor => GetRequiredService<FakeDocumentTextExtractor>();
    private FakeDocumentAnalyzer Analyzer => GetRequiredService<FakeDocumentAnalyzer>();
    private RecordingProcessingEventsHandler ProcessingEvents => GetRequiredService<RecordingProcessingEventsHandler>();
    private DocumentProcessingJobRunner Runner => GetRequiredService<DocumentProcessingJobRunner>();
    private TestClock Clock => GetRequiredService<TestClock>();

    public DocumentAnalysisFlowTests()
    {
        Extractor.Reset();
        Analyzer.Reset();
        Clock.Offset = TimeSpan.Zero;
    }

    private async Task ProcessAllAsync()
    {
        while (await Runner.RunDueJobsAsync() > 0)
        {
        }
    }

    private async Task<(ClaimDocumentDto Document, Guid ClaimId)> ProcessAsync(DocumentAnalysisResult analysis,
        DocumentCategory category = DocumentCategory.Unknown, string text = AccidentText)
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id, category: category);
        Extractor.Returns(FakeDocumentTextExtractor.OnePage(text));
        Analyzer.Returns(analysis);
        await ProcessAllAsync();
        return (document, claim.Id);
    }

    private async Task<T> AsAsync<T>(TestUser user, Func<Task<T>> action)
    {
        using (LoginAs(user))
        {
            return await action();
        }
    }

    [Fact]
    public async Task A_confident_analysis_sets_the_category_and_stores_fields_with_their_sources()
    {
        var (document, _) = await ProcessAsync(FakeDocumentAnalyzer.Result("AccidentReport", 0.9,
            FakeDocumentAnalyzer.Field(FieldKeys.IncidentDate, "14.11.2026", "Kaza Tarihi: 14.11.2026"),
            FakeDocumentAnalyzer.Field(FieldKeys.PlateNumber, "34 ABC 123", "Araç plakası: 34 ABC 123",
                box: new FieldBox(0.1, 0.3, 0.4, 0.05))));

        var processed = await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAsync(document.Id));
        (processed.Status, processed.Category, processed.IsCategoryConfirmed)
            .ShouldBe((DocumentStatus.Processed, DocumentCategory.AccidentReport, false));

        var analysis = await AsAsync(TestUsers.Operator, () => DocumentAppService.GetAnalysisAsync(document.Id, null));
        (analysis.Category, analysis.CategoryConfidence, analysis.NeedsReview, analysis.VersionNumber)
            .ShouldBe((DocumentCategory.AccidentReport, 0.9, false, 1));
        (analysis.ModelName, analysis.PromptVersion).ShouldBe(("fake-model", "test-v1"));
        var date = analysis.Fields.Single(f => f.Key == FieldKeys.IncidentDate);
        (date.Value, date.NormalizedValue, date.Type, date.PageNumber, date.SourceText)
            .ShouldBe(("14.11.2026", "2026-11-14", FieldType.Date, 1, "Kaza Tarihi: 14.11.2026"));
        analysis.Fields.Single(f => f.Key == FieldKeys.PlateNumber).BoundingBox!.Y.ShouldBe(0.3);

        var analyzed = ProcessingEvents.Analyzed.Single(e => e.ClaimDocumentId == document.Id);
        (analyzed.Category, analyzed.FieldCount, analyzed.NeedsReview).ShouldBe((DocumentCategory.AccidentReport, 2, false));
    }

    [Fact]
    public async Task The_analyzer_reads_the_stored_pages_with_every_field_schema()
    {
        await ProcessAsync(FakeDocumentAnalyzer.Result("AccidentReport", 0.9));

        var input = Analyzer.Calls.ShouldHaveSingleItem();
        input.Pages.ShouldHaveSingleItem().Text.ShouldBe(AccidentText);
        input.FieldSets.Keys.ShouldContain(DocumentCategory.Invoice);
        input.ConfirmedCategory.ShouldBeNull();
    }

    [Fact]
    public async Task An_uncertain_category_is_not_applied_and_the_document_goes_to_review()
    {
        var (document, _) = await ProcessAsync(FakeDocumentAnalyzer.Result("Invoice", 0.5));

        var reviewed = await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAsync(document.Id));
        (reviewed.Status, reviewed.Category).ShouldBe((DocumentStatus.NeedsReview, DocumentCategory.Unknown));
        var analysis = await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAnalysisAsync(document.Id, null));
        (analysis.Category, analysis.CategoryNeedsReview).ShouldBe((DocumentCategory.Invoice, true));
    }

    [Fact]
    public async Task A_confirmed_category_is_sent_to_the_analyzer_and_kept()
    {
        var (document, _) = await ProcessAsync(FakeDocumentAnalyzer.Result("Invoice", 0.9), DocumentCategory.AccidentReport);

        Analyzer.Calls.Single().ConfirmedCategory.ShouldBe(DocumentCategory.AccidentReport);
        var analysis = await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAnalysisAsync(document.Id, null));
        (analysis.Category, analysis.ClassificationMethod).ShouldBe((DocumentCategory.AccidentReport, ClassificationMethod.Confirmed));
    }

    [Fact]
    public async Task An_ungrounded_value_is_kept_for_review_not_trusted()
    {
        var (document, _) = await ProcessAsync(FakeDocumentAnalyzer.Result("AccidentReport", 0.9,
            FakeDocumentAnalyzer.Field(FieldKeys.IncidentLocation, "Ankara", "Kaza Ankara'da oldu", method: ExtractionMethod.Model)));

        var analysis = await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAnalysisAsync(document.Id, null));
        analysis.Fields.Single().ReviewReason.ShouldBe(FieldReviewReason.SourceNotFound);
        (await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAsync(document.Id))).Status.ShouldBe(DocumentStatus.NeedsReview);
    }

    [Fact]
    public async Task A_national_id_is_masked_without_the_sensitive_data_permission()
    {
        var (document, claimId) = await ProcessAsync(FakeDocumentAnalyzer.Result("AccidentReport", 0.9),
            text: "KİMLİK KARTI\nT.C. Kimlik No: 10000000146");
        Analyzer.Reset();
        using (LoginAs(TestUsers.Manager))
        {
            await DocumentAppService.ChangeCategoryAsync(document.Id, new ChangeDocumentCategoryDto { Category = DocumentCategory.IdentityDocument });
            await DocumentAppService.ReprocessAsync(document.Id);
        }

        Extractor.Returns(FakeDocumentTextExtractor.OnePage("KİMLİK KARTI\nT.C. Kimlik No: 10000000146"));
        Analyzer.Returns(FakeDocumentAnalyzer.Result("IdentityDocument", 0.9,
            FakeDocumentAnalyzer.Field(FieldKeys.NationalIdNumber, "10000000146", "T.C. Kimlik No: 10000000146")));
        await ProcessAllAsync();

        var masked = (await AsAsync(TestUsers.Operator, () => DocumentAppService.GetAnalysisAsync(document.Id, null))).Fields.Single();
        (masked.Value, masked.NormalizedValue, masked.SourceText, masked.IsMasked).ShouldBe(("*******0146", "*******0146", null, true));
        var visible = (await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAnalysisAsync(document.Id, null))).Fields.Single();
        (visible.Value, visible.IsMasked).ShouldBe(("10000000146", false));

        var claimField = (await AsAsync(TestUsers.Operator, () => DocumentAppService.GetClaimExtractedFieldsAsync(claimId))).Items.Single();
        (claimField.Value, claimField.ClaimDocumentId, claimField.DocumentCategory)
            .ShouldBe(("*******0146", document.Id, DocumentCategory.IdentityDocument));
    }

    [Fact]
    public async Task National_ids_in_page_texts_and_source_quotes_are_masked_without_the_permission()
    {
        const string text = "KİMLİK KARTI\nAdı Soyadı ALİ VELİ T.C. Kimlik No 10000000146\nEski No: 100 000 001 46";
        var (document, _) = await ProcessAsync(FakeDocumentAnalyzer.Result("IdentityDocument", 0.9,
            FakeDocumentAnalyzer.Field(FieldKeys.FullName, "ALİ VELİ T.C. Kimlik No 10000000146", "Adı Soyadı ALİ VELİ T.C. Kimlik No 10000000146")), text: text);

        var page = (await AsAsync(TestUsers.Operator, () => DocumentAppService.GetPagesAsync(document.Id, null))).Items.Single();
        page.Text.ShouldNotContain("10000000146");
        page.Text.ShouldNotContain("100 000 001 46");
        page.Text.ShouldContain("*******0146");
        var name = (await AsAsync(TestUsers.Operator, () => DocumentAppService.GetAnalysisAsync(document.Id, null))).Fields.Single();
        (name.Value, name.NormalizedValue, name.SourceText).ShouldBe(("ALİ VELİ T.C. Kimlik No *******0146",
            "ALİ VELİ T.C. Kimlik No *******0146", "Adı Soyadı ALİ VELİ T.C. Kimlik No *******0146"));

        (await AsAsync(TestUsers.Manager, () => DocumentAppService.GetPagesAsync(document.Id, null))).Items.Single().Text.ShouldBe(text);
    }

    [Fact]
    public async Task Two_runs_stored_at_the_same_moment_do_not_break_the_reads()
    {
        var (document, claimId) = await ProcessAsync(FakeDocumentAnalyzer.Result("AccidentReport", 0.9,
            FakeDocumentAnalyzer.Field(FieldKeys.PlateNumber, "34 ABC 123", "Araç plakası: 34 ABC 123")));
        using (LoginAs(TestUsers.Manager))
        await WithUnitOfWorkAsync(async () =>
        {
            var repository = GetRequiredService<IDocumentAnalysisRepository>();
            var existing = (await repository.GetListAsync(includeDetails: true)).Single();
            var documentEntity = await GetRequiredService<Embarance.Documents.IClaimDocumentRepository>().GetAsync(document.Id);
            var pages = await GetRequiredService<IDocumentPageRepository>().GetListByVersionAsync(existing.DocumentVersionId);
            var twin = new DocumentAnalysis(Guid.NewGuid(), documentEntity, existing.DocumentVersionId,
                FakeDocumentAnalyzer.Result("AccidentReport", 0.9), pages, null, Guid.NewGuid);
            Volo.Abp.ObjectHelper.TrySetProperty(twin, x => x.CreationTime, () => existing.CreationTime);
            await repository.InsertAsync(twin);
        });

        await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAnalysisAsync(document.Id, null));
        await AsAsync(TestUsers.Manager, () => DocumentAppService.GetClaimExtractedFieldsAsync(claimId));
    }

    [Fact]
    public async Task A_result_that_cannot_be_stored_fails_its_job_and_the_batch_goes_on()
    {
        var claim = await CreateClaimAsync();
        var broken = await UploadAsync(claim.Id);
        var healthy = await UploadAsync(claim.Id, OtherPdfContent, "ikinci.pdf");
        Analyzer.Returns(FakeDocumentAnalyzer.Result("AccidentReport", 0.9) with { ModelName = null! });

        await ProcessAllAsync();

        var failed = await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAsync(broken.Id));
        (failed.Status, failed.Processing!.LastErrorCode).ShouldBe((DocumentStatus.Failed, ProcessingConstants.ErrorCodes.Unexpected));
        (await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAsync(healthy.Id))).Status.ShouldBe(DocumentStatus.Processed);
    }

    [Fact]
    public async Task Reprocessing_after_a_failed_analysis_analyzes_again_without_reading_the_file()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);
        Analyzer.Throws("ModelBadResponse", isTransient: false);
        await ProcessAllAsync();

        using (LoginAs(TestUsers.Operator))
        {
            (await DocumentAppService.ReprocessAsync(document.Id)).Processing!.Stage.ShouldBe(ProcessingStage.Analysis);
        }

        await ProcessAllAsync();
        Extractor.Calls.Count.ShouldBe(1);
        (await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAsync(document.Id))).Status.ShouldBe(DocumentStatus.Processed);
    }

    [Fact]
    public async Task A_document_without_text_is_not_sent_for_analysis_and_goes_to_review()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);
        Extractor.Returns(FakeDocumentTextExtractor.OnePage("  ", ProcessingConstants.Warnings.NoTextFound));

        await ProcessAllAsync();

        Analyzer.Calls.ShouldBeEmpty();
        (await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAsync(document.Id))).Status.ShouldBe(DocumentStatus.NeedsReview);
        (await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAnalysisAsync(document.Id, null))).Category
            .ShouldBe(DocumentCategory.Unknown);
    }

    [Fact]
    public async Task A_very_long_document_is_analyzed_in_part_and_goes_to_review()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);
        var longPage = new string('a', 90_000);
        Extractor.Returns(new DocumentTextExtraction(
            [.. Enumerable.Range(1, 3).Select(n => new ExtractedPage(n, PageExtractionMethod.TextLayer, longPage, null, []))],
            [], "fake", "1.0"));

        await ProcessAllAsync();

        Analyzer.Calls.Single().Pages.Sum(p => p.Text.Length).ShouldBeLessThanOrEqualTo(ProcessingConstants.MaxAnalysisCharacters);
        (await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAsync(document.Id))).Status.ShouldBe(DocumentStatus.NeedsReview);
    }

    [Fact]
    public async Task Documents_processed_before_analysis_existed_are_analyzed_once()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);
        await Runner.RunDueJobsAsync();
        using (LoginAs(TestUsers.Manager))
        {
            // As before this feature: the text is there, the document is finished and no analysis job exists.
            await WithUnitOfWorkAsync(async () =>
            {
                var jobs = GetRequiredService<IDocumentProcessingJobRepository>();
                await jobs.DeleteAsync(j => j.Stage == ProcessingStage.Analysis);
                var documents = GetRequiredService<Embarance.Documents.IClaimDocumentRepository>();
                var entity = await documents.GetAsync(document.Id);
                entity.MarkProcessed(entity.CurrentVersion!.Id, needsReview: false);
            });
        }

        var backfill = GetRequiredService<AnalysisBackfill>();
        (await backfill.QueueMissingAsync()).ShouldBe(1);
        (await backfill.QueueMissingAsync()).ShouldBe(0);
        await ProcessAllAsync();

        (await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAnalysisAsync(document.Id, null))).Category
            .ShouldBe(DocumentCategory.AccidentReport);
    }

    [Fact]
    public async Task Claim_fields_show_the_category_they_were_read_under()
    {
        var (document, claimId) = await ProcessAsync(FakeDocumentAnalyzer.Result("AccidentReport", 0.6,
            FakeDocumentAnalyzer.Field(FieldKeys.PlateNumber, "34 ABC 123", "Araç plakası: 34 ABC 123")));

        var field = (await AsAsync(TestUsers.Manager, () => DocumentAppService.GetClaimExtractedFieldsAsync(claimId))).Items.Single();

        (field.DocumentCategory, field.AnalysisCategory, field.CategoryNeedsReview)
            .ShouldBe((DocumentCategory.Unknown, DocumentCategory.AccidentReport, true));
    }

    [Fact]
    public async Task The_claim_lists_the_fields_of_its_current_documents()
    {
        var claim = await CreateClaimAsync();
        var report = await UploadAsync(claim.Id);
        var invoice = await UploadAsync(claim.Id, OtherPdfContent, "fatura.pdf");
        Extractor.Returns(FakeDocumentTextExtractor.OnePage(AccidentText));
        Extractor.Returns(FakeDocumentTextExtractor.OnePage("FATURA\nGenel Toplam: 12.450,75 TL"));
        Analyzer.Returns(FakeDocumentAnalyzer.Result("AccidentReport", 0.9,
            FakeDocumentAnalyzer.Field(FieldKeys.PlateNumber, "34 ABC 123", "Araç plakası: 34 ABC 123")));
        Analyzer.Returns(FakeDocumentAnalyzer.Result("Invoice", 0.9,
            FakeDocumentAnalyzer.Field(FieldKeys.InvoiceAmount, "12.450,75", "Genel Toplam: 12.450,75 TL"),
            FakeDocumentAnalyzer.Field(FieldKeys.Currency, "TL", "Genel Toplam: 12.450,75 TL")));
        await ProcessAllAsync();

        var fields = (await AsAsync(TestUsers.Manager, () => DocumentAppService.GetClaimExtractedFieldsAsync(claim.Id))).Items;

        fields.Select(f => (f.ClaimDocumentId, f.Key, f.NormalizedValue)).ShouldBe(
            [(report.Id, FieldKeys.PlateNumber, "34ABC123"), (invoice.Id, FieldKeys.InvoiceAmount, "12450.75"),
             (invoice.Id, FieldKeys.Currency, "TRY")], ignoreOrder: true);
    }

    [Fact]
    public async Task A_transient_analysis_failure_is_retried_and_a_permanent_one_fails_the_document()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);
        Analyzer.Throws(ProcessingConstants.ErrorCodes.ServiceUnavailable, isTransient: true);
        await ProcessAllAsync();

        var waiting = await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAsync(document.Id));
        (waiting.Status, waiting.Processing!.Stage, waiting.Processing.Status)
            .ShouldBe((DocumentStatus.Queued, ProcessingStage.Analysis, ProcessingJobStatus.Pending));

        Analyzer.Throws("ModelBadResponse", isTransient: false);
        Clock.Offset += TimeSpan.FromMinutes(1);
        await ProcessAllAsync();

        var failed = await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAsync(document.Id));
        (failed.Status, failed.Processing!.LastErrorCode).ShouldBe((DocumentStatus.Failed, "ModelBadResponse"));
        ProcessingEvents.Failed.Single(e => e.ClaimDocumentId == document.Id).ErrorCode.ShouldBe("ModelBadResponse");
    }

    [Fact]
    public async Task A_document_waiting_for_analysis_cannot_be_reprocessed()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);
        await Runner.RunDueJobsAsync();

        using (LoginAs(TestUsers.Manager))
        {
            (await Should.ThrowAsync<BusinessException>(() => DocumentAppService.ReprocessAsync(document.Id)))
                .Code.ShouldBe(ExceptionCodes.Document.ProcessingInProgress);
        }
    }

    [Fact]
    public async Task The_analysis_of_a_replaced_version_is_dropped()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);
        await Runner.RunDueJobsAsync();
        using (LoginAs(TestUsers.Manager))
        {
            await DocumentAppService.UploadVersionAsync(document.Id, new UploadDocumentVersionDto { File = File(OtherPdfContent) });
        }

        await ProcessAllAsync();

        Analyzer.Calls.Count.ShouldBe(1);
        var analysis = await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAnalysisAsync(document.Id, null));
        analysis.VersionNumber.ShouldBe(2);
    }

    [Fact]
    public async Task A_document_without_an_analysis_has_none_and_other_tenants_see_nothing()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);

        using (LoginAs(TestUsers.Manager))
        {
            (await Should.ThrowAsync<BusinessException>(() => DocumentAppService.GetAnalysisAsync(document.Id, null)))
                .Code.ShouldBe(ExceptionCodes.Document.AnalysisNotFound);
        }

        await ProcessAllAsync();
        using (LoginAs(TestUsers.OtherTenantManager))
        {
            (await Should.ThrowAsync<BusinessException>(() => DocumentAppService.GetAnalysisAsync(document.Id, null)))
                .Code.ShouldBe(ExceptionCodes.Document.NotFound);
        }
    }
}
