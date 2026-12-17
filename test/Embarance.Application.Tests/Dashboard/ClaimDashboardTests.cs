using System;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Dtos.Claims;
using Embarance.Enums;
using Embarance.Fakes;
using Embarance.Findings;
using Embarance.Processing;
using Embarance.Security;
using Embarance.Services.Claims;
using Embarance.Services.Dashboard;
using Shouldly;
using Xunit;

namespace Embarance.Dashboard;

public class ClaimDashboardTests : EmbaranceApplicationTestBase
{
    private FakeDocumentTextExtractor Extractor => GetRequiredService<FakeDocumentTextExtractor>();
    private FakeDocumentAnalyzer Analyzer => GetRequiredService<FakeDocumentAnalyzer>();
    private IDashboardAppService DashboardAppService => GetRequiredService<IDashboardAppService>();
    private TestClock Clock => GetRequiredService<TestClock>();

    public ClaimDashboardTests()
    {
        Extractor.Reset();
        Analyzer.Reset();
        GetRequiredService<FakeClaimSummarizer>().Reset();
        Clock.Offset = TimeSpan.Zero;
    }

    private async Task RunPipelineAsync()
    {
        while (await GetRequiredService<DocumentProcessingJobRunner>().RunDueJobsAsync() > 0)
        {
        }

        Clock.Offset += FindingConstants.AnalysisDelay + TimeSpan.FromSeconds(1);
        while (await GetRequiredService<ClaimAnalysisRunner>().RunDueAsync() > 0)
        {
        }
    }

    /// <summary>A claim whose report reads a different plate (a finding to review), one whose upload cannot be read,
    /// and one with an SLA that has passed.</summary>
    private async Task<(ClaimFileDetailDto Mismatch, ClaimFileDetailDto Failed, ClaimFileDetailDto Late)> CreateClaimsAsync()
    {
        var mismatch = await CreateClaimAsync(plate: "34 ABC 123");
        await UploadAsync(mismatch.Id, [.. PdfContent, 1]);
        Extractor.Returns(FakeDocumentTextExtractor.OnePage("Plaka: 34 ABC 128"));
        Analyzer.Returns(FakeDocumentAnalyzer.Result(nameof(DocumentCategory.AccidentReport), 0.9,
            FakeDocumentAnalyzer.Field(FieldKeys.PlateNumber, "34 ABC 128", "Plaka: 34 ABC 128")));

        var failed = await CreateClaimAsync();
        await UploadAsync(failed.Id, [.. PdfContent, 2]);
        Extractor.Throws(ProcessingConstants.ErrorCodes.Unexpected, isTransient: false);

        ClaimFileDetailDto late;
        using (LoginAs(TestUsers.Manager))
        {
            late = await ClaimAppService.CreateAsync(new CreateClaimFileDto { PolicyNumber = "POL-3", SlaDueAt = Clock.Now.AddHours(1) });
        }

        await RunPipelineAsync();
        Clock.Offset += TimeSpan.FromHours(2);
        return (mismatch, failed, late);
    }

    [Fact]
    public async Task The_dashboard_counts_open_claims_reviews_missing_documents_failures_and_sla()
    {
        var (mismatch, failed, late) = await CreateClaimsAsync();

        using (LoginAs(TestUsers.Manager))
        {
            var dashboard = await DashboardAppService.GetAsync();

            dashboard.OpenClaims.ShouldBe(3);
            dashboard.ClaimsByStatus.Sum(s => s.Count).ShouldBe(3);
            dashboard.ClaimsAwaitingReview.ShouldBeGreaterThanOrEqualTo(1);
            // No claim has every required document.
            dashboard.ClaimsMissingDocuments.ShouldBe(3);
            dashboard.DocumentsFailed.ShouldBe(1);
            dashboard.SlaOverdue.ShouldBe(1);
            dashboard.RecentClaims.Select(c => c.Id).ShouldBe([late.Id, failed.Id, mismatch.Id], ignoreOrder: true);
        }
    }

    [Fact]
    public async Task A_user_who_sees_only_assigned_claims_gets_counts_of_those()
    {
        var (mismatch, _, _) = await CreateClaimsAsync();
        using (LoginAs(TestUsers.Manager))
        {
            await ClaimAppService.AssignAsync(mismatch.Id, new AssignClaimFileDto { UserId = TestUsers.Adjuster.Id });
        }

        using (LoginAs(TestUsers.Adjuster))
        {
            var dashboard = await DashboardAppService.GetAsync();

            (dashboard.OpenClaims, dashboard.DocumentsFailed, dashboard.SlaOverdue).ShouldBe((1, 0, 0));
            dashboard.RecentClaims.Single().Id.ShouldBe(mismatch.Id);
        }

        using (LoginAs(TestUsers.OtherTenantManager))
        {
            (await DashboardAppService.GetAsync()).OpenClaims.ShouldBe(0);
        }
    }

    [Fact]
    public async Task Claim_list_rows_show_missing_documents_and_whether_they_need_review()
    {
        var (mismatch, _, late) = await CreateClaimsAsync();

        using (LoginAs(TestUsers.Manager))
        {
            var rows = (await ClaimAppService.GetListAsync(new ClaimFileListInput())).Items.ToDictionary(r => r.Id);

            rows[mismatch.Id].NeedsReview.ShouldBeTrue();
            rows[mismatch.Id].MissingDocumentCount.ShouldBeGreaterThan(0);
            rows[late.Id].NeedsReview.ShouldBeFalse();
            rows[late.Id].MissingDocumentCount.ShouldBeGreaterThan(0);
        }
    }
}
