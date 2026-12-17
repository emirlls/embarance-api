using System;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Dtos.Findings;
using Embarance.Dtos.Reports;
using Embarance.Dtos.Reviews;
using Embarance.Enums;
using Embarance.Fakes;
using Embarance.Findings;
using Embarance.Processing;
using Embarance.Security;
using Embarance.Services.Findings;
using Embarance.Services.Reports;
using Embarance.Services.Reviews;
using Shouldly;
using Volo.Abp.Authorization;
using Volo.Abp.Validation;
using Xunit;

namespace Embarance.Reports;

public class PilotMetricsAppServiceTests : EmbaranceApplicationTestBase
{
    private FakeDocumentTextExtractor Extractor => GetRequiredService<FakeDocumentTextExtractor>();
    private FakeDocumentAnalyzer Analyzer => GetRequiredService<FakeDocumentAnalyzer>();
    private DocumentProcessingJobRunner DocumentRunner => GetRequiredService<DocumentProcessingJobRunner>();
    private ClaimAnalysisRunner ClaimRunner => GetRequiredService<ClaimAnalysisRunner>();
    private IClaimAnalysisAppService AnalysisAppService => GetRequiredService<IClaimAnalysisAppService>();
    private IDocumentReviewAppService ReviewAppService => GetRequiredService<IDocumentReviewAppService>();
    private IPilotMetricsAppService MetricsAppService => GetRequiredService<IPilotMetricsAppService>();
    private TestClock Clock => GetRequiredService<TestClock>();

    public PilotMetricsAppServiceTests()
    {
        Extractor.Reset();
        Analyzer.Reset();
        GetRequiredService<FakeClaimSummarizer>().Reset();
        Clock.Offset = TimeSpan.Zero;
    }

    private PilotMetricsInput Today => new() { From = Clock.Now.Date.AddDays(-1), To = Clock.Now.Date.AddDays(2) };

    [Fact]
    public async Task The_report_measures_the_tenants_processing_corrections_and_finding_reviews()
    {
        var claim = await CreateClaimAsync(plate: "34 ABC 123");
        var document = await UploadAsync(claim.Id);
        Extractor.Returns(FakeDocumentTextExtractor.OnePage("Plaka: 34 ABC 128\nKaza Tarihi: 14.11.2026"));
        Analyzer.Returns(FakeDocumentAnalyzer.Result(nameof(DocumentCategory.AccidentReport), 0.9,
            FakeDocumentAnalyzer.Field(FieldKeys.PlateNumber, "34 ABC 128", "Plaka: 34 ABC 128"),
            FakeDocumentAnalyzer.Field(FieldKeys.IncidentDate, "14.11.2026", "Kaza Tarihi: 14.11.2026")));
        Clock.Offset += TimeSpan.FromSeconds(30);
        while (await DocumentRunner.RunDueJobsAsync() > 0)
        {
        }

        Clock.Offset += FindingConstants.AnalysisDelay + TimeSpan.FromSeconds(1);
        while (await ClaimRunner.RunDueAsync() > 0)
        {
        }

        using (LoginAs(TestUsers.Manager))
        {
            var mismatch = (await AnalysisAppService.GetFindingsAsync(claim.Id)).Items.First(f => f.RuleCode == ClaimRuleCodes.ValueMismatch);
            await AnalysisAppService.ReviewFindingAsync(mismatch.Id,
                new ReviewFindingDto { Status = FindingReviewStatus.Dismissed, Note = "Plaka doğru" });
            await ReviewAppService.DecideFieldAsync(document.Id,
                new DecideFieldDto { FieldKey = FieldKeys.PlateNumber, Kind = FieldDecisionKind.Corrected, Value = "34 ABC 123" });

            var report = await MetricsAppService.GetAsync(Today);

            (report.DocumentVersionsUploaded, report.DocumentVersionsCompleted).ShouldBe((1, 1));
            report.AverageCompletionSeconds!.Value.ShouldBeGreaterThanOrEqualTo(30);
            (report.TextExtractionFinished, report.TextExtractionSuccessRate).ShouldBe((1, (double?)1));
            (report.ModelFields, report.FieldsCorrected).ShouldBe((2, 1));
            report.FieldCorrectionRate.ShouldBe(0.5);
            report.FindingsDismissed.ShouldBe(1);
            report.FindingFalsePositiveRate.ShouldNotBeNull();
            report.NotMeasured.ShouldContain(PilotMetricsDto.FieldAccuracy);
        }

        using (LoginAs(TestUsers.OtherTenantManager))
        {
            var other = await MetricsAppService.GetAsync(Today);
            (other.DocumentVersionsUploaded, other.ModelFields, other.FindingsDetected).ShouldBe((0, 0, 0));
        }
    }

    [Fact]
    public async Task Only_claim_managers_and_tenant_admins_see_the_report()
    {
        using (LoginAs(TestUsers.Adjuster))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => MetricsAppService.GetAsync(Today));
        }
    }

    [Fact]
    public async Task The_period_must_run_forwards_and_span_at_most_a_year()
    {
        using (LoginAs(TestUsers.Manager))
        {
            await Should.ThrowAsync<AbpValidationException>(() =>
                MetricsAppService.GetAsync(new PilotMetricsInput { From = Clock.Now, To = Clock.Now.AddDays(-1) }));
            await Should.ThrowAsync<AbpValidationException>(() =>
                MetricsAppService.GetAsync(new PilotMetricsInput { From = Clock.Now.AddDays(-400), To = Clock.Now }));
        }
    }
}
