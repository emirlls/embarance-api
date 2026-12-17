using System;
using Embarance.Constants;
using Embarance.Enums;
using Shouldly;
using Xunit;

namespace Embarance.Findings;

public class ClaimAnalysisTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Delay = FindingConstants.AnalysisDelay;

    private static ClaimAnalysis New() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now);

    [Fact]
    public void Requests_that_come_together_are_analyzed_once_after_the_last_one()
    {
        var analysis = New();
        analysis.Start(Now).ShouldBeFalse();

        analysis.Request(Now + TimeSpan.FromSeconds(5));
        analysis.Start(Now + Delay).ShouldBeFalse();
        analysis.Start(Now + TimeSpan.FromSeconds(5) + Delay).ShouldBeTrue();
        analysis.Status.ShouldBe(ClaimAnalysisStatus.Running);
    }

    [Fact]
    public void A_request_during_a_run_runs_it_again_after_it_completes()
    {
        var analysis = New();
        analysis.Start(Now + Delay).ShouldBeTrue();
        analysis.Request(Now + Delay + TimeSpan.FromSeconds(1));

        analysis.Complete([], "m", "v1", null, Now + Delay + TimeSpan.FromSeconds(2));

        (analysis.Status, analysis.AttemptCount).ShouldBe((ClaimAnalysisStatus.Pending, 0));
        analysis.DueAt.ShouldBe(Now + Delay + TimeSpan.FromSeconds(1) + Delay);
        analysis.CompletedAt.ShouldNotBeNull();
    }

    [Fact]
    public void A_run_whose_lease_was_taken_over_no_longer_owns_the_analysis()
    {
        var analysis = New();
        analysis.Start(Now + Delay).ShouldBeTrue();
        var first = analysis.RunId!.Value;
        analysis.IsCurrentRun(first).ShouldBeTrue();

        var takeover = Now + Delay + FindingConstants.AnalysisLease;
        analysis.Start(takeover).ShouldBeTrue();
        var second = analysis.RunId!.Value;

        second.ShouldNotBe(first);
        analysis.IsCurrentRun(first).ShouldBeFalse();
        analysis.IsCurrentRun(second).ShouldBeTrue();
        analysis.Complete([], "m", "v1", null, takeover);
        analysis.IsCurrentRun(second).ShouldBeFalse();
    }

    [Fact]
    public void A_completed_analysis_keeps_its_summary_with_the_model_that_wrote_it()
    {
        var analysis = New();
        analysis.Start(Now + Delay);
        var source = new FindingEvidence(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, "Tarih: 14.11.2026", "14.11.2026", null);
        analysis.Complete([new SummaryStatement("Olay 14.11.2026 tarihinde oldu.", [source])], "qwen", "claim-summary-v1",
            "NoSupportedSentence", Now + Delay);

        (analysis.Status, analysis.SummaryModel, analysis.SummaryPromptVersion, analysis.SummaryWarning)
            .ShouldBe((ClaimAnalysisStatus.Completed, "qwen", "claim-summary-v1", "NoSupportedSentence"));
        analysis.Summary.ShouldHaveSingleItem().Sources.ShouldBe([source]);
    }

    [Fact]
    public void A_failure_is_retried_then_fails_and_a_new_request_starts_over()
    {
        var analysis = New();
        var time = Now + Delay;
        for (var attempt = 1; attempt <= FindingConstants.MaxAnalysisAttempts; attempt++)
        {
            analysis.Start(time).ShouldBeTrue();
            analysis.Fail("Unexpected", time);
            time += TimeSpan.FromHours(1);
        }

        analysis.Status.ShouldBe(ClaimAnalysisStatus.Failed);
        analysis.Start(time).ShouldBeFalse();

        analysis.Request(time);
        analysis.Start(time + Delay).ShouldBeTrue();
        analysis.AttemptCount.ShouldBe(1);
    }

    [Fact]
    public void A_run_whose_worker_died_is_taken_again_after_its_lease()
    {
        var analysis = New();
        analysis.Start(Now + Delay).ShouldBeTrue();

        analysis.Start(Now + Delay + TimeSpan.FromSeconds(1)).ShouldBeFalse();
        analysis.Start(Now + Delay + FindingConstants.AnalysisLease).ShouldBeTrue();
        analysis.AttemptCount.ShouldBe(2);
    }
}
