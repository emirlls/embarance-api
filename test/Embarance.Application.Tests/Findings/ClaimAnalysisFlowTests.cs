using Volo.Abp.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Embarance.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Dtos.Claims;
using Embarance.Dtos.Documents;
using Embarance.Dtos.Findings;
using Embarance.Enums;
using Embarance.Fakes;
using Embarance.Findings;
using Embarance.Processing;
using Embarance.Security;
using Embarance.Services.Findings;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization;
using Xunit;

namespace Embarance.Findings;

public class ClaimAnalysisFlowTests : EmbaranceApplicationTestBase
{
    private const string NationalId = "10000000146";

    private FakeDocumentTextExtractor Extractor => GetRequiredService<FakeDocumentTextExtractor>();
    private FakeDocumentAnalyzer Analyzer => GetRequiredService<FakeDocumentAnalyzer>();
    private FakeClaimSummarizer Summarizer => GetRequiredService<FakeClaimSummarizer>();
    private DocumentProcessingJobRunner DocumentRunner => GetRequiredService<DocumentProcessingJobRunner>();
    private ClaimAnalysisRunner ClaimRunner => GetRequiredService<ClaimAnalysisRunner>();
    private IClaimAnalysisAppService AnalysisAppService => GetRequiredService<IClaimAnalysisAppService>();
    private IClaimRequirementAppService RequirementAppService => GetRequiredService<IClaimRequirementAppService>();
    private TestClock Clock => GetRequiredService<TestClock>();
    private byte _upload;

    public ClaimAnalysisFlowTests()
    {
        Extractor.Reset();
        Analyzer.Reset();
        Summarizer.Reset();
        Clock.Offset = TimeSpan.Zero;
    }

    private static AnalyzedField Field(string key, string value, string source) => FakeDocumentAnalyzer.Field(key, value, source);

    private static readonly AnalyzedField[] Accident =
    [
        Field(FieldKeys.IncidentDate, "14.11.2026", "Kaza Tarihi: 14.11.2026"),
        Field(FieldKeys.IncidentLocation, "Kadıköy Moda Caddesi", "Yer: Kadıköy Moda Caddesi"),
        Field(FieldKeys.PlateNumber, "34 ABC 123", "Plaka: 34 ABC 123"),
        Field(FieldKeys.NationalIdNumber, NationalId, $"T.C. Kimlik No: {NationalId}")
    ];

    /// <summary>Uploads a document whose page holds the fields' quotes and lets processing analyze it.</summary>
    private async Task<ClaimDocumentDto> AddDocumentAsync(Guid claimId, DocumentCategory category, params AnalyzedField[] fields)
    {
        var document = await UploadAsync(claimId, [.. PdfContent, ++_upload]);
        Extractor.Returns(FakeDocumentTextExtractor.OnePage(string.Join("\n", fields.Select(f => f.SourceText).Append(category.ToString()))));
        Analyzer.Returns(FakeDocumentAnalyzer.Result(category.ToString(), 0.9, fields));
        while (await DocumentRunner.RunDueJobsAsync() > 0)
        {
        }

        return document;
    }

    /// <summary>Lets the requested claim analyses become due and run.</summary>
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

    private Task<ListResultDto<ClaimFindingDto>> FindingsAsync(Guid claimId, TestUser? user = null, bool includeRetired = false)
        => AsAsync(user ?? TestUsers.Manager, () => AnalysisAppService.GetFindingsAsync(claimId, includeRetired));

    [Fact]
    public async Task Missing_documents_and_a_plate_that_differs_from_the_claim_are_listed_with_their_sources()
    {
        var claim = await CreateClaimAsync(plate: "34 ABD 123");
        var accident = await AddDocumentAsync(claim.Id, DocumentCategory.AccidentReport, Accident);
        await AnalyzeClaimsAsync();

        var findings = (await FindingsAsync(claim.Id)).Items;
        findings.Where(f => f.Kind == FindingKind.MissingDocument).Select(f => f.Category).ShouldBe(
            [DocumentCategory.VehicleRegistration, DocumentCategory.DriverLicense, DocumentCategory.PolicyDocument], ignoreOrder: true);
        var plate = findings.Single(f => f.Kind == FindingKind.Inconsistency);
        (plate.RuleCode, plate.FieldKey, plate.Severity, plate.ReviewStatus)
            .ShouldBe((ClaimRuleCodes.ValueMismatch, FieldKeys.PlateNumber, FindingSeverity.High, FindingReviewStatus.Open));
        var source = plate.Evidence.Single(e => !e.IsClaimRecord);
        (source.ClaimDocumentId, source.PageNumber, source.SourceText, source.Category)
            .ShouldBe((accident.Id, 1, "Plaka: 34 ABC 123", DocumentCategory.AccidentReport));
        plate.Evidence.Single(e => e.IsClaimRecord).Value.ShouldBe("34ABD123");
    }

    [Fact]
    public async Task The_summary_keeps_only_sourced_sentences_and_shows_facts_and_the_checklist()
    {
        var claim = await CreateClaimAsync();
        var accident = await AddDocumentAsync(claim.Id, DocumentCategory.AccidentReport, Accident);
        Summarizer.Returns(
            new SummarySentence("Kaza 14.11.2026 tarihinde Kadıköy Moda Caddesi'nde oldu.", ["f1", "f2"]),
            new SummarySentence("Sürücü kusurludur, hasar ödenmelidir.", ["f1"]));
        await AnalyzeClaimsAsync();

        var analysis = await AsAsync(TestUsers.Auditor, () => AnalysisAppService.GetAsync(claim.Id));

        (analysis.Status, analysis.SummaryModel, analysis.SummaryWarning).ShouldBe((ClaimAnalysisStatus.Completed, "fake-summary", null));
        var sentence = analysis.IncidentSummary.ShouldHaveSingleItem();
        sentence.IsVerified.ShouldBeTrue();
        sentence.Sources.ShouldAllBe(s => s.ClaimDocumentId == accident.Id);
        Summarizer.Calls.Single().ShouldNotContain(f => f.Key == FieldKeys.NationalIdNumber);

        analysis.KeyFacts.Single(f => f.Key == FieldKeys.IncidentDate).NormalizedValue.ShouldBe("2026-11-14");
        analysis.Documents.ShouldHaveSingleItem().Category.ShouldBe(DocumentCategory.AccidentReport);
        var report = analysis.Checklist.Single(c => c.Category == DocumentCategory.AccidentReport);
        report.IsPresent.ShouldBeTrue();
        report.Fields.ShouldAllBe(f => f.IsPresent);
        analysis.Checklist.Single(c => c.Category == DocumentCategory.PolicyDocument).IsPresent.ShouldBeFalse();
        analysis.MissingItems.Count.ShouldBe(3);
        analysis.Inconsistencies.ShouldBeEmpty();
        analysis.ReviewPoints.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Without_the_model_the_summary_states_the_facts_and_what_is_not_verified()
    {
        var claim = await CreateClaimAsync();
        await AddDocumentAsync(claim.Id, DocumentCategory.AccidentReport, Accident[0]);
        Summarizer.Throws(ProcessingConstants.ErrorCodes.ServiceUnavailable);
        await AnalyzeClaimsAsync();

        var analysis = await AsAsync(TestUsers.Manager, () => AnalysisAppService.GetAsync(claim.Id));

        (analysis.Status, analysis.SummaryWarning).ShouldBe((ClaimAnalysisStatus.Completed, ProcessingConstants.ErrorCodes.ServiceUnavailable));
        analysis.IncidentSummary.ShouldContain(s => s.Text == "Olay tarihi: 14.11.2026." && s.IsVerified);
        analysis.IncidentSummary.ShouldContain(s => s.Text == $"Olay yeri {ClaimNarrative.NotVerified}." && !s.IsVerified);
        analysis.MissingItems.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task A_decision_needs_the_permission_and_a_reason_and_stays_until_the_difference_is_gone()
    {
        var claim = await CreateClaimAsync(plate: "34 ABD 123");
        var accident = await AddDocumentAsync(claim.Id, DocumentCategory.AccidentReport, Accident);
        await AnalyzeClaimsAsync();
        var plate = (await FindingsAsync(claim.Id)).Items.Single(f => f.Kind == FindingKind.Inconsistency);

        await Should.ThrowAsync<AbpAuthorizationException>(() => AsAsync(TestUsers.Operator,
            () => AnalysisAppService.ReviewFindingAsync(plate.Id, new ReviewFindingDto { Status = FindingReviewStatus.Confirmed })));
        (await Should.ThrowAsync<BusinessException>(() => AsAsync(TestUsers.Adjuster,
                () => AnalysisAppService.ReviewFindingAsync(plate.Id, new ReviewFindingDto { Status = FindingReviewStatus.Confirmed }))))
            .Code.ShouldBe(ExceptionCodes.Finding.NotFound);
        (await Should.ThrowAsync<BusinessException>(() => AsAsync(TestUsers.Manager,
                () => AnalysisAppService.ReviewFindingAsync(plate.Id, new ReviewFindingDto { Status = FindingReviewStatus.Dismissed }))))
            .Code.ShouldBe(ExceptionCodes.Finding.ReasonRequired);

        var dismissed = await AsAsync(TestUsers.Manager, () => AnalysisAppService.ReviewFindingAsync(plate.Id,
            new ReviewFindingDto { Status = FindingReviewStatus.Dismissed, Note = "Plaka değişikliği ruhsatta belgeli" }));
        (dismissed.ReviewStatus, dismissed.ReviewedByUserId).ShouldBe((FindingReviewStatus.Dismissed, TestUsers.Manager.Id));

        await AsAsync(TestUsers.Manager, () => AnalysisAppService.AnalyzeAsync(claim.Id));
        await AnalyzeClaimsAsync();
        (await FindingsAsync(claim.Id)).Items.Single(f => f.Id == plate.Id).ReviewStatus.ShouldBe(FindingReviewStatus.Dismissed);

        await AsAsync(TestUsers.Manager, () => DocumentAppService.RejectAsync(accident.Id, new RejectDocumentDto { Reason = "Okunaksız" }));
        await AnalyzeClaimsAsync();
        (await FindingsAsync(claim.Id)).Items.ShouldNotContain(f => f.Id == plate.Id);
        var retired = (await FindingsAsync(claim.Id, includeRetired: true)).Items.Single(f => f.Id == plate.Id);
        (retired.IsActive, retired.ReviewStatus).ShouldBe((false, FindingReviewStatus.Dismissed));
    }

    [Fact]
    public async Task Review_decisions_are_kept_in_order_with_their_notes_masked_and_stored_values_read_by_name()
    {
        var claim = await CreateClaimAsync(plate: "34 ABD 123");
        await AddDocumentAsync(claim.Id, DocumentCategory.AccidentReport, Accident);
        await AnalyzeClaimsAsync();
        var plate = (await FindingsAsync(claim.Id)).Items.Single(f => f.Kind == FindingKind.Inconsistency);

        await AsAsync(TestUsers.Manager, () => AnalysisAppService.ReviewFindingAsync(plate.Id,
            new ReviewFindingDto { Status = FindingReviewStatus.Dismissed, Note = $"Ruhsat sahibi TC {NationalId} ile doğrulandı" }));
        await AsAsync(TestUsers.Manager, () => AnalysisAppService.ReviewFindingAsync(plate.Id,
            new ReviewFindingDto { Status = FindingReviewStatus.Open }));

        var hidden = (await FindingsAsync(claim.Id, TestUsers.Operator)).Items.Single(f => f.Id == plate.Id);
        hidden.ReviewHistory.Select(r => (r.Status, r.Note)).ShouldBe([
            (FindingReviewStatus.Dismissed, "Ruhsat sahibi TC *******0146 ile doğrulandı"), (FindingReviewStatus.Open, (string?)null)
        ]);
        (await FindingsAsync(claim.Id)).Items.Single(f => f.Id == plate.Id).ReviewHistory[0].Note.ShouldContain(NationalId);

        var stored = await WithUnitOfWorkAsync(async () =>
        {
            var dbContext = await GetRequiredService<IDbContextProvider<IEmbaranceDbContext>>().GetDbContextAsync();
            return await ((DbContext)dbContext).Database
                .SqlQueryRaw<string>("SELECT evidence || review_history AS \"Value\" FROM claim_findings").ToListAsync();
        });
        stored.ShouldContain(json => json.Contains("\"AccidentReport\"") && json.Contains("\"Dismissed\""));
    }

    [Fact]
    public async Task The_review_queue_holds_claims_with_open_findings_and_an_adjuster_sees_only_their_own()
    {
        var mine = await CreateClaimAsync();
        var other = await CreateClaimAsync();
        await AsAsync(TestUsers.Manager, () => ClaimAppService.AssignAsync(mine.Id, new AssignClaimFileDto { UserId = TestUsers.Adjuster.Id }));
        await AnalyzeClaimsAsync();

        var queue = await AsAsync(TestUsers.Manager, () => AnalysisAppService.GetReviewQueueAsync(new PagedResultRequestDto()));
        queue.TotalCount.ShouldBe(2);
        queue.Items.ShouldAllBe(i => i.HighestSeverity == FindingSeverity.High && i.OpenFindingCount == 4);

        var adjusterQueue = await AsAsync(TestUsers.Adjuster, () => AnalysisAppService.GetReviewQueueAsync(new PagedResultRequestDto()));
        adjusterQueue.Items.ShouldHaveSingleItem().ClaimFileId.ShouldBe(mine.Id);

        foreach (var finding in (await FindingsAsync(other.Id)).Items)
        {
            await AsAsync(TestUsers.Manager, () => AnalysisAppService.ReviewFindingAsync(finding.Id,
                new ReviewFindingDto { Status = FindingReviewStatus.Confirmed }));
        }

        (await AsAsync(TestUsers.Manager, () => AnalysisAppService.GetReviewQueueAsync(new PagedResultRequestDto())))
            .Items.ShouldHaveSingleItem().ClaimNumber.ShouldBe(mine.ClaimNumber);
    }

    [Fact]
    public async Task The_checklist_is_the_tenants_own_and_changing_it_analyzes_open_claims_again()
    {
        var claim = await CreateClaimAsync();
        await AnalyzeClaimsAsync();

        var current = await AsAsync(TestUsers.Operator, () => RequirementAppService.GetAsync());
        (current.IsDefault, current.Documents.Count).ShouldBe((true, 4));
        await Should.ThrowAsync<AbpAuthorizationException>(() => AsAsync(TestUsers.Operator,
            () => RequirementAppService.UpdateAsync(new UpdateClaimRequirementSetDto())));
        (await Should.ThrowAsync<BusinessException>(() => AsAsync(TestUsers.Manager, () => RequirementAppService.UpdateAsync(
                new UpdateClaimRequirementSetDto { Documents = [new() { Category = DocumentCategory.Invoice, RequiredFields = [FieldKeys.ChassisNumber] }] }))))
            .Code.ShouldBe(ExceptionCodes.Finding.InvalidRequirement);

        var updated = await AsAsync(TestUsers.Manager, () => RequirementAppService.UpdateAsync(new UpdateClaimRequirementSetDto
        {
            Documents = [new() { Category = DocumentCategory.Invoice, RequiredFields = [FieldKeys.InvoiceAmount] }]
        }));
        updated.IsDefault.ShouldBeFalse();
        await AnalyzeClaimsAsync();

        (await FindingsAsync(claim.Id)).Items.ShouldHaveSingleItem().Category.ShouldBe(DocumentCategory.Invoice);
        (await AsAsync(TestUsers.OtherTenantManager, () => RequirementAppService.GetAsync())).IsDefault.ShouldBeTrue();
    }

    [Fact]
    public async Task Sources_hide_national_ids_without_the_sensitive_data_permission()
    {
        var claim = await CreateClaimAsync(plate: "34 ABD 123");
        await AddDocumentAsync(claim.Id, DocumentCategory.AccidentReport,
            Field(FieldKeys.PlateNumber, "34 ABC 123", $"Plaka: 34 ABC 123 Sürücü TC {NationalId}"));
        await AnalyzeClaimsAsync();

        string Source(ListResultDto<ClaimFindingDto> findings)
            => findings.Items.Single(f => f.Kind == FindingKind.Inconsistency).Evidence.Single(e => !e.IsClaimRecord).SourceText!;

        Source(await FindingsAsync(claim.Id, TestUsers.Operator)).ShouldBe("Plaka: 34 ABC 123 Sürücü TC *******0146");
        Source(await FindingsAsync(claim.Id, TestUsers.Manager)).ShouldContain(NationalId);
    }

    [Fact]
    public async Task Key_facts_and_the_summary_hide_national_ids_and_the_model_never_sees_one()
    {
        var claim = await CreateClaimAsync();
        await AddDocumentAsync(claim.Id, DocumentCategory.AccidentReport, Accident[0],
            Field(FieldKeys.IncidentDescription, $"Sürücü TC {NationalId} arkadan çarpıldı", $"Anlatım: Sürücü TC {NationalId} arkadan çarpıldı"));
        Summarizer.Returns(new SummarySentence("Sürücü TC *******0146 arkadan çarpıldı.", ["f2"]));
        await AnalyzeClaimsAsync();

        Summarizer.Calls.Single().ShouldAllBe(f => !f.Value.Contains(NationalId) && !f.NormalizedValue.Contains(NationalId));
        var hidden = await AsAsync(TestUsers.Operator, () => AnalysisAppService.GetAsync(claim.Id));
        hidden.KeyFacts.Single(f => f.Key == FieldKeys.IncidentDescription).Value.ShouldBe("Sürücü TC *******0146 arkadan çarpıldı");
        hidden.IncidentSummary.ShouldHaveSingleItem().Text.ShouldNotContain(NationalId);
        var shown = await AsAsync(TestUsers.Manager, () => AnalysisAppService.GetAsync(claim.Id));
        shown.KeyFacts.Single(f => f.Key == FieldKeys.IncidentDescription).Value.ShouldContain(NationalId);
    }

    [Fact]
    public async Task An_analysis_that_keeps_failing_gives_up_and_does_not_hold_up_the_others()
    {
        var broken = await CreateClaimAsync();
        GetRequiredService<ClaimAnalysisFaults>().FailingClaims[broken.Id] = true;
        var other = await CreateClaimAsync();

        for (var tick = 0; tick < FindingConstants.MaxAnalysisAttempts + 2; tick++)
        {
            Clock.Offset += TimeSpan.FromMinutes(10);
            await ClaimRunner.RunDueAsync();
        }

        var analyses = await WithUnitOfWorkAsync(async () =>
        {
            using (LoginAs(TestUsers.Manager))
            {
                var repository = GetRequiredService<IClaimAnalysisRepository>();
                return (await repository.FindByClaimAsync(broken.Id), await repository.FindByClaimAsync(other.Id));
            }
        });
        (analyses.Item1!.Status, analyses.Item1.AttemptCount, analyses.Item1.LastErrorCode)
            .ShouldBe((ClaimAnalysisStatus.Failed, FindingConstants.MaxAnalysisAttempts, ProcessingConstants.ErrorCodes.Unexpected));
        analyses.Item2!.Status.ShouldBe(ClaimAnalysisStatus.Completed);
    }

    [Fact]
    public async Task Another_tenant_cannot_see_the_analysis()
    {
        var claim = await CreateClaimAsync();
        await AnalyzeClaimsAsync();

        (await Should.ThrowAsync<BusinessException>(() => AsAsync(TestUsers.OtherTenantManager, () => AnalysisAppService.GetAsync(claim.Id))))
            .Code.ShouldBe(ExceptionCodes.Claim.NotFound);
    }
}
