using System;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Dtos.Documents;
using Embarance.Enums;
using Embarance.Fakes;
using Embarance.Security;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Xunit;

namespace Embarance.Processing;

public class DocumentProcessingTests : EmbaranceApplicationTestBase
{
    private FakeDocumentTextExtractor Extractor => GetRequiredService<FakeDocumentTextExtractor>();
    private FakeDocumentAnalyzer Analyzer => GetRequiredService<FakeDocumentAnalyzer>();
    private RecordingProcessingEventsHandler ProcessingEvents => GetRequiredService<RecordingProcessingEventsHandler>();
    private DocumentProcessingJobRunner Runner => GetRequiredService<DocumentProcessingJobRunner>();
    private TestClock Clock => GetRequiredService<TestClock>();

    public DocumentProcessingTests()
    {
        Extractor.Reset();
        Analyzer.Reset();
        Clock.Offset = TimeSpan.Zero;
    }

    /// <summary>Runs the worker until nothing is due: text extraction, then the analysis it queues.</summary>
    private async Task ProcessAllAsync()
    {
        while (await Runner.RunDueJobsAsync() > 0)
        {
        }
    }

    private async Task<ClaimDocumentDto> GetDocumentAsync(Guid id, TestUser? as_ = null)
    {
        using (LoginAs(as_ ?? TestUsers.Manager))
        {
            return await DocumentAppService.GetAsync(id);
        }
    }

    private async Task<ClaimDocumentDto> UploadToNewClaimAsync(TestUser? as_ = null)
    {
        var claim = await CreateClaimAsync(as_);
        return await UploadAsync(claim.Id, as_: as_);
    }

    /// <summary>Moves the clock past the next retry, then runs the worker once.</summary>
    private async Task RunLaterAsync(TimeSpan by)
    {
        Clock.Offset += by;
        await Runner.RunDueJobsAsync();
    }

    [Fact]
    public async Task An_upload_queues_a_processing_job_for_its_version()
    {
        var document = await UploadToNewClaimAsync();

        var processing = (await GetDocumentAsync(document.Id)).Processing.ShouldNotBeNull();
        processing.Status.ShouldBe(ProcessingJobStatus.Pending);
        processing.Stage.ShouldBe(ProcessingStage.TextExtraction);
        processing.VersionNumber.ShouldBe(1);
        processing.AttemptCount.ShouldBe(0);
    }

    [Fact]
    public async Task A_processed_document_has_its_page_texts_and_announces_them()
    {
        var document = await UploadToNewClaimAsync();
        Extractor.Returns(FakeDocumentTextExtractor.OnePage("KAZA TESPIT TUTANAGI 34ABC123"));

        (await Runner.RunDueJobsAsync()).ShouldBe(1);

        // The text is in; the document stays in processing until it is analyzed.
        var extractedOnly = await GetDocumentAsync(document.Id);
        extractedOnly.Status.ShouldBe(DocumentStatus.Processing);
        (extractedOnly.Processing!.Stage, extractedOnly.Processing.Status).ShouldBe((ProcessingStage.Analysis, ProcessingJobStatus.Pending));
        Extractor.Calls.ShouldHaveSingleItem().Content.ShouldBe(PdfContent);

        await ProcessAllAsync();

        var processed = await GetDocumentAsync(document.Id);
        processed.Status.ShouldBe(DocumentStatus.Processed);
        (processed.Processing!.Stage, processed.Processing.Status).ShouldBe((ProcessingStage.Analysis, ProcessingJobStatus.Succeeded));
        processed.Processing.AttemptCount.ShouldBe(1);

        using (LoginAs(TestUsers.Manager))
        {
            var page = (await DocumentAppService.GetPagesAsync(document.Id, versionNumber: null)).Items.ShouldHaveSingleItem();
            page.PageNumber.ShouldBe(1);
            page.Method.ShouldBe(PageExtractionMethod.TextLayer);
            page.Text.ShouldContain("34ABC123");
        }

        var extracted = ProcessingEvents.Extracted.Single(e => e.ClaimDocumentId == document.Id);
        extracted.PageCount.ShouldBe(1);
        extracted.NeedsReview.ShouldBeFalse();
        extracted.TenantId.ShouldBe(TestUsers.TenantA);
    }

    [Fact]
    public async Task Ocr_lines_keep_their_position_and_confidence()
    {
        var document = await UploadToNewClaimAsync();
        Extractor.Returns(FakeDocumentTextExtractor.ScannedPage("RUHSAT", 0.92));
        await ProcessAllAsync();

        using (LoginAs(TestUsers.Manager))
        {
            var page = (await DocumentAppService.GetPagesAsync(document.Id, versionNumber: 1)).Items.Single();
            page.Method.ShouldBe(PageExtractionMethod.Ocr);
            page.OcrConfidence.ShouldBe(0.92);
            var block = page.Blocks.ShouldHaveSingleItem();
            (block.Text, block.X, block.Y, block.Width, block.Height).ShouldBe(("RUHSAT", 0.1, 0.2, 0.5, 0.05));
        }
    }

    [Theory]
    [InlineData(ProcessingConstants.Warnings.NoTextFound)]
    [InlineData(ProcessingConstants.Warnings.LowOcrConfidence)]
    public async Task An_unreliable_result_sends_the_document_to_review(string warning)
    {
        var document = await UploadToNewClaimAsync();
        Extractor.Returns(warning == ProcessingConstants.Warnings.NoTextFound
            ? FakeDocumentTextExtractor.OnePage("", warning)
            : FakeDocumentTextExtractor.ScannedPage("KAZA TESPIT", 0.4) with { Warnings = [warning] });

        await ProcessAllAsync();

        (await GetDocumentAsync(document.Id)).Status.ShouldBe(DocumentStatus.NeedsReview);
        ProcessingEvents.Extracted.Single(e => e.ClaimDocumentId == document.Id).NeedsReview.ShouldBeTrue();
    }

    [Fact]
    public async Task A_transient_failure_is_retried_later()
    {
        var document = await UploadToNewClaimAsync();
        Extractor.Throws(ProcessingConstants.ErrorCodes.ServiceUnavailable, isTransient: true);

        await ProcessAllAsync();

        var waiting = await GetDocumentAsync(document.Id);
        waiting.Status.ShouldBe(DocumentStatus.Queued);
        waiting.Processing!.Status.ShouldBe(ProcessingJobStatus.Pending);
        waiting.Processing.LastErrorCode.ShouldBe(ProcessingConstants.ErrorCodes.ServiceUnavailable);
        (await Runner.RunDueJobsAsync()).ShouldBe(0);

        await RunLaterAsync(ProcessingConstants.RetryBaseDelay + TimeSpan.FromSeconds(1));
        await ProcessAllAsync();

        (await GetDocumentAsync(document.Id)).Status.ShouldBe(DocumentStatus.Processed);
        Extractor.Calls.Count.ShouldBe(2);
    }

    [Fact]
    public async Task A_permanent_failure_fails_the_document_at_once()
    {
        var document = await UploadToNewClaimAsync();
        Extractor.Throws("CorruptFile", isTransient: false);

        await Runner.RunDueJobsAsync();

        var failed = await GetDocumentAsync(document.Id);
        failed.Status.ShouldBe(DocumentStatus.Failed);
        failed.Processing!.Status.ShouldBe(ProcessingJobStatus.Failed);
        failed.Processing.LastErrorCode.ShouldBe("CorruptFile");
        ProcessingEvents.Failed.Single(e => e.ClaimDocumentId == document.Id).ErrorCode.ShouldBe("CorruptFile");
    }

    [Fact]
    public async Task The_document_fails_after_the_last_allowed_attempt()
    {
        var document = await UploadToNewClaimAsync();
        for (var attempt = 0; attempt < ProcessingConstants.MaxAttempts; attempt++)
        {
            Extractor.Throws(ProcessingConstants.ErrorCodes.Timeout, isTransient: true);
        }

        await Runner.RunDueJobsAsync();
        await RunLaterAsync(TimeSpan.FromMinutes(1));
        await RunLaterAsync(TimeSpan.FromMinutes(2));

        var failed = await GetDocumentAsync(document.Id);
        failed.Status.ShouldBe(DocumentStatus.Failed);
        failed.Processing!.AttemptCount.ShouldBe(ProcessingConstants.MaxAttempts);
        Extractor.Calls.Count.ShouldBe(ProcessingConstants.MaxAttempts);
    }

    [Fact]
    public async Task The_job_of_a_replaced_version_is_skipped()
    {
        var document = await UploadToNewClaimAsync();
        using (LoginAs(TestUsers.Manager))
        {
            await DocumentAppService.UploadVersionAsync(document.Id, new UploadDocumentVersionDto { File = File(OtherPdfContent) });
        }

        Extractor.Returns(FakeDocumentTextExtractor.OnePage("YENI SURUM"));
        await ProcessAllAsync();

        Extractor.Calls.ShouldHaveSingleItem().Content.ShouldBe(OtherPdfContent);
        var current = await GetDocumentAsync(document.Id);
        current.Status.ShouldBe(DocumentStatus.Processed);
        current.Processing!.VersionNumber.ShouldBe(2);
        using (LoginAs(TestUsers.Manager))
        {
            (await DocumentAppService.GetPagesAsync(document.Id, versionNumber: null)).Items.Single().Text.ShouldBe("YENI SURUM");
        }
    }

    [Fact]
    public async Task Jobs_of_every_tenant_are_processed_in_their_own_tenant()
    {
        var documentA = await UploadToNewClaimAsync(TestUsers.Manager);
        var documentB = await UploadToNewClaimAsync(TestUsers.OtherTenantManager);

        (await Runner.RunDueJobsAsync()).ShouldBe(2);
        await ProcessAllAsync();

        (await GetDocumentAsync(documentA.Id, TestUsers.Manager)).Status.ShouldBe(DocumentStatus.Processed);
        (await GetDocumentAsync(documentB.Id, TestUsers.OtherTenantManager)).Status.ShouldBe(DocumentStatus.Processed);
        ProcessingEvents.Extracted.Single(e => e.ClaimDocumentId == documentB.Id).TenantId.ShouldBe(TestUsers.TenantB);
    }

    [Fact]
    public async Task Pages_of_another_tenants_document_are_not_found()
    {
        var document = await UploadToNewClaimAsync();
        await Runner.RunDueJobsAsync();

        using (LoginAs(TestUsers.OtherTenantManager))
        {
            (await Should.ThrowAsync<BusinessException>(() => DocumentAppService.GetPagesAsync(document.Id, null)))
                .Code.ShouldBe(ExceptionCodes.Document.NotFound);
        }
    }

    [Fact]
    public async Task A_failed_document_can_be_reprocessed()
    {
        var document = await UploadToNewClaimAsync();
        Extractor.Throws("CorruptFile", isTransient: false);
        await Runner.RunDueJobsAsync();

        using (LoginAs(TestUsers.Operator))
        {
            var queued = await DocumentAppService.ReprocessAsync(document.Id);
            queued.Status.ShouldBe(DocumentStatus.Queued);
            queued.Processing!.Status.ShouldBe(ProcessingJobStatus.Pending);
        }

        await ProcessAllAsync();
        (await GetDocumentAsync(document.Id)).Status.ShouldBe(DocumentStatus.Processed);
    }

    [Fact]
    public async Task A_document_that_is_still_being_processed_cannot_be_reprocessed()
    {
        var document = await UploadToNewClaimAsync();

        using (LoginAs(TestUsers.Manager))
        {
            (await Should.ThrowAsync<BusinessException>(() => DocumentAppService.ReprocessAsync(document.Id)))
                .Code.ShouldBe(ExceptionCodes.Document.ProcessingInProgress);
        }
    }

    [Fact]
    public async Task An_auditor_cannot_reprocess()
    {
        var document = await UploadToNewClaimAsync();

        using (LoginAs(TestUsers.Auditor))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => DocumentAppService.ReprocessAsync(document.Id));
        }
    }
}
