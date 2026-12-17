using System;
using Embarance.Enums;
using Embarance.Reports;
using Shouldly;
using Xunit;

namespace Embarance.Reports;

public class PilotReportTests
{
    private static readonly DateTime T0 = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    private static PilotDataset Empty => new([], [], [], [], [], []);

    private static PilotJobRow Job(Guid version, ProcessingStage stage, ProcessingJobStatus status, int attempts = 1,
        string? error = null, DateTime? completedAt = null)
        => new(version, stage, status, attempts, error, completedAt);

    [Fact]
    public void Nothing_measured_gives_counts_of_zero_and_no_rates()
    {
        var report = PilotReport.Calculate(Empty);

        report.DocumentVersionsUploaded.ShouldBe(0);
        report.TextExtractionSuccessRate.ShouldBeNull();
        report.RetryRecoveryRate.ShouldBeNull();
        report.AverageCompletionSeconds.ShouldBeNull();
        report.P95CompletionSeconds.ShouldBeNull();
        report.FieldCorrectionRate.ShouldBeNull();
        report.FindingFalsePositiveRate.ShouldBeNull();
        report.ReviewsPerReviewerDay.ShouldBeNull();
    }

    [Fact]
    public void Text_extraction_success_counts_finished_jobs_and_ignores_superseded_ones()
    {
        var v = Guid.NewGuid();
        var report = PilotReport.Calculate(Empty with
        {
            Jobs =
            [
                Job(v, ProcessingStage.TextExtraction, ProcessingJobStatus.Succeeded),
                Job(v, ProcessingStage.TextExtraction, ProcessingJobStatus.Succeeded),
                Job(v, ProcessingStage.TextExtraction, ProcessingJobStatus.Succeeded),
                Job(v, ProcessingStage.TextExtraction, ProcessingJobStatus.Failed, error: "Corrupt"),
                Job(v, ProcessingStage.TextExtraction, ProcessingJobStatus.Failed, error: "Superseded"),
                Job(v, ProcessingStage.TextExtraction, ProcessingJobStatus.Running),
                Job(v, ProcessingStage.Analysis, ProcessingJobStatus.Failed, error: "Timeout")
            ]
        });

        (report.TextExtractionFinished, report.TextExtractionSucceeded).ShouldBe((4, 3));
        report.TextExtractionSuccessRate.ShouldBe(0.75);
    }

    [Fact]
    public void Retry_recovery_is_the_share_of_retried_jobs_that_finally_succeeded()
    {
        var v = Guid.NewGuid();
        var report = PilotReport.Calculate(Empty with
        {
            Jobs =
            [
                Job(v, ProcessingStage.TextExtraction, ProcessingJobStatus.Succeeded, attempts: 2),
                Job(v, ProcessingStage.Analysis, ProcessingJobStatus.Succeeded, attempts: 3),
                Job(v, ProcessingStage.Analysis, ProcessingJobStatus.Failed, attempts: 3, error: "Timeout"),
                Job(v, ProcessingStage.Analysis, ProcessingJobStatus.Pending, attempts: 2),
                Job(v, ProcessingStage.Analysis, ProcessingJobStatus.Succeeded, attempts: 1)
            ]
        });

        (report.JobsRetried, report.JobsRecoveredByRetry).ShouldBe((3, 2));
        report.RetryRecoveryRate!.Value.ShouldBe(2.0 / 3, 1e-9);
    }

    [Fact]
    public void Completion_time_runs_from_upload_to_the_last_successful_analysis_with_nearest_rank_p95()
    {
        var versions = new PilotVersionRow[20];
        var jobs = new PilotJobRow[21];
        for (var i = 0; i < 20; i++)
        {
            var id = Guid.NewGuid();
            versions[i] = new PilotVersionRow(id, T0);
            jobs[i] = Job(id, ProcessingStage.Analysis, ProcessingJobStatus.Succeeded, completedAt: T0.AddSeconds(i + 1));
        }

        // A reprocessed version: its last analysis counts.
        jobs[20] = Job(versions[0].VersionId, ProcessingStage.Analysis, ProcessingJobStatus.Succeeded, completedAt: T0.AddSeconds(100));
        var unfinished = Guid.NewGuid();

        var report = PilotReport.Calculate(Empty with
        {
            Versions = [.. versions, new PilotVersionRow(unfinished, T0)],
            Jobs = [.. jobs, Job(unfinished, ProcessingStage.TextExtraction, ProcessingJobStatus.Succeeded, completedAt: T0.AddSeconds(5))]
        });

        report.DocumentVersionsUploaded.ShouldBe(21);
        report.DocumentVersionsCompleted.ShouldBe(20);
        // 100, 2, 3, ..., 20 seconds.
        report.AverageCompletionSeconds!.Value.ShouldBe((100 + 209) / 20.0, 1e-9);
        report.P95CompletionSeconds.ShouldBe(20);
    }

    [Fact]
    public void Field_correction_rate_is_the_share_of_model_fields_whose_last_decision_changed_or_rejected_them()
    {
        var v = Guid.NewGuid();
        var report = PilotReport.Calculate(Empty with
        {
            ModelFields = [new(v, "PlateNumber"), new(v, "IncidentDate"), new(v, "PolicyNumber"), new(v, "PlateNumber")],
            Decisions =
            [
                new(v, "PlateNumber", FieldDecisionKind.Corrected, T0),
                new(v, "PlateNumber", FieldDecisionKind.Confirmed, T0.AddMinutes(1)),
                new(v, "IncidentDate", FieldDecisionKind.Rejected, T0),
                new(v, "PolicyNumber", FieldDecisionKind.Confirmed, T0),
                // Added by a person: the model had no such field.
                new(v, "InsuredName", FieldDecisionKind.Corrected, T0)
            ]
        });

        (report.ModelFields, report.FieldsCorrected, report.FieldsRejected, report.FieldsAddedByReviewers).ShouldBe((3, 0, 1, 1));
        report.FieldCorrectionRate!.Value.ShouldBe(1.0 / 3, 1e-9);
    }

    [Fact]
    public void Finding_false_positive_rate_is_dismissed_among_reviewed()
    {
        var report = PilotReport.Calculate(Empty with
        {
            Findings = [FindingReviewStatus.Open, FindingReviewStatus.Confirmed, FindingReviewStatus.Confirmed, FindingReviewStatus.Dismissed]
        });

        (report.FindingsDetected, report.FindingsReviewed, report.FindingsDismissed).ShouldBe((4, 3, 1));
        report.FindingFalsePositiveRate!.Value.ShouldBe(1.0 / 3, 1e-9);
    }

    [Fact]
    public void Reviews_per_reviewer_day_averages_over_days_a_reviewer_completed_any()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var report = PilotReport.Calculate(Empty with
        {
            Reviews =
            [
                new(a, T0), new(a, T0.AddHours(3)), new(a, T0.AddDays(1)),
                new(b, T0), new(null, T0)
            ]
        });

        report.DocumentReviewsCompleted.ShouldBe(5);
        // Reviewer-days: (a, day 1), (a, day 2), (b, day 1); the review with no user is not attributed.
        report.ReviewsPerReviewerDay!.Value.ShouldBe(4 / 3.0, 1e-9);
    }
}
