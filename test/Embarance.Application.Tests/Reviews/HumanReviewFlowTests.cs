using System;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Dtos.Claims;
using Embarance.Dtos.Documents;
using Embarance.Dtos.Findings;
using Embarance.Dtos.Reviews;
using Embarance.Enums;
using Embarance.Fakes;
using Embarance.Findings;
using Embarance.Processing;
using Embarance.Security;
using Embarance.Services.Findings;
using Embarance.Services.Reviews;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Xunit;

namespace Embarance.Reviews;

public class HumanReviewFlowTests : EmbaranceApplicationTestBase
{
    private const string NationalId = "10000000146";

    private FakeDocumentTextExtractor Extractor => GetRequiredService<FakeDocumentTextExtractor>();
    private FakeDocumentAnalyzer Analyzer => GetRequiredService<FakeDocumentAnalyzer>();
    private DocumentProcessingJobRunner DocumentRunner => GetRequiredService<DocumentProcessingJobRunner>();
    private ClaimAnalysisRunner ClaimRunner => GetRequiredService<ClaimAnalysisRunner>();
    private IClaimAnalysisAppService AnalysisAppService => GetRequiredService<IClaimAnalysisAppService>();
    private IDocumentReviewAppService ReviewAppService => GetRequiredService<IDocumentReviewAppService>();
    private IClaimNoteAppService NoteAppService => GetRequiredService<IClaimNoteAppService>();
    private IClaimTaskAppService TaskAppService => GetRequiredService<IClaimTaskAppService>();
    private TestClock Clock => GetRequiredService<TestClock>();
    private byte _upload;

    public HumanReviewFlowTests()
    {
        Extractor.Reset();
        Analyzer.Reset();
        GetRequiredService<FakeClaimSummarizer>().Reset();
        Clock.Offset = TimeSpan.Zero;
    }

    private static AnalyzedField Field(string key, string value, string source) => FakeDocumentAnalyzer.Field(key, value, source);

    /// <summary>Uploads a document whose page reads <paramref name="pageText"/> and lets processing analyze it.</summary>
    private async Task<ClaimDocumentDto> AddDocumentAsync(Guid claimId, DocumentCategory category, string pageText, params AnalyzedField[] fields)
    {
        var document = await UploadAsync(claimId, [.. PdfContent, ++_upload]);
        Extractor.Returns(FakeDocumentTextExtractor.OnePage(pageText));
        Analyzer.Returns(FakeDocumentAnalyzer.Result(category.ToString(), 0.9, fields));
        while (await DocumentRunner.RunDueJobsAsync() > 0)
        {
        }

        return document;
    }

    private Task<ClaimDocumentDto> AddReportAsync(Guid claimId, params AnalyzedField[] fields)
        => AddDocumentAsync(claimId, DocumentCategory.AccidentReport, string.Join("\n", fields.Select(f => f.SourceText)), fields);

    private async Task AnalyzeClaimsAsync()
    {
        Clock.Offset += FindingConstants.AnalysisDelay + TimeSpan.FromSeconds(1);
        while (await ClaimRunner.RunDueAsync() > 0)
        {
        }
    }

    private async Task<T> AsAsync<T>(TestUser user, Func<Task<T>> action)
    {
        using (LoginAs(user))
        {
            return await action();
        }
    }

    private Task<DocumentReviewDto> DecideAsync(Guid documentId, string key, FieldDecisionKind kind, string? value = null,
        string? note = null, TestUser? user = null)
        => AsAsync(user ?? TestUsers.Manager, () => ReviewAppService.DecideFieldAsync(documentId,
            new DecideFieldDto { FieldKey = key, Kind = kind, Value = value, Note = note }));

    private async Task<ClaimFindingDto[]> ActiveMismatchesAsync(Guid claimId)
        => (await AsAsync(TestUsers.Manager, () => AnalysisAppService.GetFindingsAsync(claimId))).Items
            .Where(f => f.RuleCode == ClaimRuleCodes.ValueMismatch).ToArray();

    [Fact]
    public async Task A_corrected_value_replaces_the_models_for_the_claim_while_both_stay_visible()
    {
        var claim = await CreateClaimAsync(plate: "34 ABC 123");
        var report = await AddReportAsync(claim.Id, Field(FieldKeys.PlateNumber, "34 ABC 128", "Plaka: 34 ABC 128"));
        await AnalyzeClaimsAsync();
        (await ActiveMismatchesAsync(claim.Id)).Length.ShouldBe(1);

        var review = await DecideAsync(report.Id, FieldKeys.PlateNumber, FieldDecisionKind.Corrected, "34 abc 123", "OCR 3'ü 8 okumuş");
        await AnalyzeClaimsAsync();

        var plate = review.Fields.Single(f => f.Key == FieldKeys.PlateNumber);
        (plate.Value, plate.NormalizedValue, plate.ModelValue, plate.Decision, plate.NeedsReview)
            .ShouldBe(("34 abc 123", "34ABC123", "34 ABC 128", (FieldDecisionKind?)FieldDecisionKind.Corrected, false));
        var decision = plate.Decisions.Single();
        (decision.Note, decision.DecidedByUserId).ShouldBe(("OCR 3'ü 8 okumuş", (Guid?)TestUsers.Manager.Id));
        (await ActiveMismatchesAsync(claim.Id)).ShouldBeEmpty();
        (await AsAsync(TestUsers.Manager, () => DocumentAppService.GetAnalysisAsync(report.Id, null)))
            .Fields.Single().Value.ShouldBe("34 ABC 128");
    }

    [Fact]
    public async Task Deciding_needs_the_permission_and_a_value_valid_for_the_field()
    {
        var claim = await CreateClaimAsync();
        var report = await AddReportAsync(claim.Id, Field(FieldKeys.PlateNumber, "34 ABC 123", "Plaka: 34 ABC 123"));

        await Should.ThrowAsync<AbpAuthorizationException>(() =>
            DecideAsync(report.Id, FieldKeys.PlateNumber, FieldDecisionKind.Confirmed, user: TestUsers.Auditor));
        (await Should.ThrowAsync<BusinessException>(() => DecideAsync(report.Id, FieldKeys.PlateNumber, FieldDecisionKind.Corrected, "ABC")))
            .Code.ShouldBe(ExceptionCodes.FieldReview.InvalidValue);
        (await Should.ThrowAsync<BusinessException>(() =>
                DecideAsync(report.Id, FieldKeys.PlateNumber, FieldDecisionKind.Confirmed, user: TestUsers.OtherTenantManager)))
            .Code.ShouldBe(ExceptionCodes.Document.NotFound);
    }

    [Fact]
    public async Task A_document_leaves_review_once_every_doubtful_field_has_a_decision()
    {
        var claim = await CreateClaimAsync();
        // The quote is not on the page: the value needs a look.
        var report = await AddDocumentAsync(claim.Id, DocumentCategory.AccidentReport, "Kaza Tarihi: 14.11.2026",
            Field(FieldKeys.IncidentDate, "14.11.2026", "Kaza Tarihi: 14.11.2026"),
            Field(FieldKeys.IncidentLocation, "Moda", "Yer: Moda"));
        (await AsAsync(TestUsers.Manager, () => ReviewAppService.GetAsync(report.Id))).Status.ShouldBe(DocumentStatus.NeedsReview);

        var refused = await Should.ThrowAsync<BusinessException>(() => AsAsync(TestUsers.Manager, () => ReviewAppService.CompleteAsync(report.Id)));
        refused.Code.ShouldBe(ExceptionCodes.Document.ReviewIncomplete);
        refused.Data[ExceptionDataKeys.Fields].ShouldBe(FieldKeys.IncidentLocation);

        await DecideAsync(report.Id, FieldKeys.IncidentLocation, FieldDecisionKind.Confirmed, user: TestUsers.Operator);
        var completed = await AsAsync(TestUsers.Operator, () => ReviewAppService.CompleteAsync(report.Id));

        (completed.Status, completed.ReviewCompletedByUserId).ShouldBe((DocumentStatus.Processed, (Guid?)TestUsers.Operator.Id));
        (await AsAsync(TestUsers.Manager, () => AnalysisAppService.GetAsync(claim.Id))).ReviewPoints
            .ShouldNotContain(p => p.ClaimDocumentId == report.Id);
    }

    [Fact]
    public async Task Sensitive_values_and_notes_are_masked_without_the_permission()
    {
        var claim = await CreateClaimAsync();
        var report = await AddDocumentAsync(claim.Id, DocumentCategory.DriverLicense, "TC: 10000000147",
            Field(FieldKeys.NationalIdNumber, "10000000147", "TC: 10000000147"));

        await DecideAsync(report.Id, FieldKeys.NationalIdNumber, FieldDecisionKind.Corrected, NationalId, $"Doğrusu {NationalId}");

        var hidden = (await AsAsync(TestUsers.Operator, () => ReviewAppService.GetAsync(report.Id))).Fields.Single();
        (hidden.IsMasked, hidden.Value, hidden.ModelValue).ShouldBe((true, "*******0146", "*******0147"));
        hidden.Decisions.Single().Value.ShouldBe("*******0146");
        hidden.Decisions.Single().Note.ShouldBe("Doğrusu *******0146");
        (await AsAsync(TestUsers.Manager, () => ReviewAppService.GetAsync(report.Id))).Fields.Single().Value.ShouldBe(NationalId);
    }

    [Fact]
    public async Task A_note_is_kept_unchanged_and_only_its_author_may_delete_it()
    {
        var claim = await CreateClaimAsync();
        using (LoginAs(TestUsers.Manager))
        {
            await ClaimAppService.AssignAsync(claim.Id, new AssignClaimFileDto { UserId = TestUsers.Adjuster.Id });
        }

        var note = await AsAsync(TestUsers.Adjuster, () => NoteAppService.CreateAsync(claim.Id,
            new CreateClaimNoteDto { Text = $"  Sigortalı {NationalId} arandı " }));

        note.Text.ShouldBe("Sigortalı *******0146 arandı");
        (await AsAsync(TestUsers.Manager, () => NoteAppService.GetListAsync(claim.Id))).Items.Single().Text.ShouldContain(NationalId);
        (await Should.ThrowAsync<BusinessException>(() => AsAsync(TestUsers.Manager, () => DeleteNoteAsync(note.Id))))
            .Code.ShouldBe(ExceptionCodes.Note.NotAuthor);
        await Should.ThrowAsync<AbpAuthorizationException>(() => AsAsync(TestUsers.Auditor,
            () => NoteAppService.CreateAsync(claim.Id, new CreateClaimNoteDto { Text = "x" })));

        await AsAsync(TestUsers.Adjuster, () => DeleteNoteAsync(note.Id));
        (await AsAsync(TestUsers.Manager, () => NoteAppService.GetListAsync(claim.Id))).Items.ShouldBeEmpty();
    }

    private async Task<bool> DeleteNoteAsync(Guid id)
    {
        await NoteAppService.DeleteAsync(id);
        return true;
    }

    [Fact]
    public async Task A_task_reaches_its_assignee_who_completes_it()
    {
        var claim = await CreateClaimAsync();
        var due = DateTime.UtcNow.AddDays(1);

        (await Should.ThrowAsync<BusinessException>(() => AsAsync(TestUsers.Manager, () => TaskAppService.CreateAsync(claim.Id,
                new CreateClaimTaskDto { Title = "Ekspertiz iste", AssignedUserId = TestUsers.OtherTenantManager.Id }))))
            .Code.ShouldBe(ExceptionCodes.ClaimTask.AssigneeNotFound);
        var task = await AsAsync(TestUsers.Manager, () => TaskAppService.CreateAsync(claim.Id,
            new CreateClaimTaskDto { Title = "Ekspertiz iste", AssignedUserId = TestUsers.Adjuster.Id, DueAt = due }));

        // The claim is not the adjuster's, but the task is.
        var mine = await AsAsync(TestUsers.Adjuster, () => TaskAppService.GetMyListAsync(new GetMyTasksInput()));
        (mine.TotalCount, mine.Items.Single().Id, mine.Items.Single().ClaimNumber).ShouldBe((1L, task.Id, claim.ClaimNumber));
        var done = await AsAsync(TestUsers.Adjuster, () => TaskAppService.CompleteAsync(task.Id));

        (done.Status, done.ClosedByUserId).ShouldBe((ClaimTaskStatus.Completed, (Guid?)TestUsers.Adjuster.Id));
        (await AsAsync(TestUsers.Adjuster, () => TaskAppService.GetMyListAsync(new GetMyTasksInput()))).TotalCount.ShouldBe(0);
        (await Should.ThrowAsync<BusinessException>(() => AsAsync(TestUsers.Manager, () => TaskAppService.CancelAsync(task.Id))))
            .Code.ShouldBe(ExceptionCodes.ClaimTask.NotOpen);
        await Should.ThrowAsync<AbpAuthorizationException>(() => AsAsync(TestUsers.Auditor,
            () => TaskAppService.CreateAsync(claim.Id, new CreateClaimTaskDto { Title = "x" })));
        (await Should.ThrowAsync<BusinessException>(() => AsAsync(TestUsers.OtherTenantManager, () => TaskAppService.CancelAsync(task.Id))))
            .Code.ShouldBe(ExceptionCodes.ClaimTask.NotFound);
    }

    [Fact]
    public async Task The_timeline_shows_every_decision_on_the_claim_in_order()
    {
        var claim = await CreateClaimAsync(plate: "34 ABC 123");
        var report = await AddReportAsync(claim.Id, Field(FieldKeys.PlateNumber, "34 ABC 128", "Plaka: 34 ABC 128"));
        await AnalyzeClaimsAsync();
        var mismatch = (await ActiveMismatchesAsync(claim.Id)).Single();
        await AsAsync(TestUsers.Manager, () => AnalysisAppService.ReviewFindingAsync(mismatch.Id,
            new ReviewFindingDto { Status = FindingReviewStatus.Confirmed, Note = "Kontrol edilecek" }));
        await DecideAsync(report.Id, FieldKeys.PlateNumber, FieldDecisionKind.Corrected, "34 ABC 123");
        await AsAsync(TestUsers.Manager, () => NoteAppService.CreateAsync(claim.Id, new CreateClaimNoteDto { Text = "Plaka düzeltildi" }));
        var task = await AsAsync(TestUsers.Manager, () => TaskAppService.CreateAsync(claim.Id, new CreateClaimTaskDto { Title = "Kapat" }));
        await AsAsync(TestUsers.Manager, () => TaskAppService.CompleteAsync(task.Id));
        await AsAsync(TestUsers.Manager, () => DocumentAppService.RejectAsync(report.Id, new RejectDocumentDto { Reason = "Kopya" }));

        var timeline = (await AsAsync(TestUsers.Manager, () => ClaimAppService.GetTimelineAsync(claim.Id))).Items;

        timeline.Select(e => e.Type).ShouldBe([
            TimelineEntryType.StatusChanged, TimelineEntryType.DocumentUploaded, TimelineEntryType.FindingReviewed,
            TimelineEntryType.FieldDecided, TimelineEntryType.NoteAdded, TimelineEntryType.TaskCreated,
            TimelineEntryType.TaskCompleted, TimelineEntryType.DocumentRejected
        ]);
        timeline.ShouldAllBe(e => e.UserId == TestUsers.Manager.Id);
        var decided = timeline.Single(e => e.Type == TimelineEntryType.FieldDecided);
        (decided.ClaimDocumentId, decided.FieldKey, decided.FieldDecision, decided.Value)
            .ShouldBe(((Guid?)report.Id, FieldKeys.PlateNumber, (FieldDecisionKind?)FieldDecisionKind.Corrected, "34 ABC 123"));
        timeline.Single(e => e.Type == TimelineEntryType.FindingReviewed).Text.ShouldBe("Kontrol edilecek");
        timeline.Single(e => e.Type == TimelineEntryType.DocumentRejected).Text.ShouldBe("Kopya");
    }
}
