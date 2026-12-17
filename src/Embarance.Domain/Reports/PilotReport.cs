using System;
using System.Collections.Generic;
using System.Linq;
using Embarance.Constants;
using Embarance.Enums;

namespace Embarance.Reports;

public sealed record PilotVersionRow(Guid VersionId, DateTime UploadedAt);

public sealed record PilotJobRow(Guid VersionId, ProcessingStage Stage, ProcessingJobStatus Status, int AttemptCount,
    string? LastErrorCode, DateTime? CompletedAt);

public sealed record PilotModelFieldRow(Guid VersionId, string FieldKey);

public sealed record PilotDecisionRow(Guid VersionId, string FieldKey, FieldDecisionKind Kind, DateTime DecidedAt);

public sealed record PilotReviewRow(Guid? UserId, DateTime CompletedAt);

/// <summary>
/// What a pilot period left behind: the document versions uploaded in it with their jobs, model fields and decisions,
/// the findings detected in it and the document reviews completed in it.
/// </summary>
public sealed record PilotDataset(
    IReadOnlyList<PilotVersionRow> Versions,
    IReadOnlyList<PilotJobRow> Jobs,
    IReadOnlyList<PilotModelFieldRow> ModelFields,
    IReadOnlyList<PilotDecisionRow> Decisions,
    IReadOnlyList<FindingReviewStatus> Findings,
    IReadOnlyList<PilotReviewRow> Reviews);

/// <summary>A rate is <c>null</c> when nothing was there to measure, never a made-up zero.</summary>
public sealed record PilotReportResult(
    int DocumentVersionsUploaded,
    int DocumentVersionsCompleted,
    double? AverageCompletionSeconds,
    double? P95CompletionSeconds,
    int TextExtractionFinished,
    int TextExtractionSucceeded,
    double? TextExtractionSuccessRate,
    int JobsRetried,
    int JobsRecoveredByRetry,
    double? RetryRecoveryRate,
    int ModelFields,
    int FieldsCorrected,
    int FieldsRejected,
    int FieldsAddedByReviewers,
    double? FieldCorrectionRate,
    int FindingsDetected,
    int FindingsReviewed,
    int FindingsDismissed,
    double? FindingFalsePositiveRate,
    int DocumentReviewsCompleted,
    double? ReviewsPerReviewerDay);

/// <summary>
/// The pilot measures of the spec (§17) that the system's own records answer. Accuracy against the truth (field values,
/// source references, missing documents) needs a labelled evaluation set and is not computed here; no targets are set.
/// </summary>
public static class PilotReport
{
    private const double Percentile = 0.95;

    public static PilotReportResult Calculate(PilotDataset data)
    {
        var (completed, average, p95) = Completion(data);
        var finishedExtraction = data.Jobs
            .Where(j => j.Stage == ProcessingStage.TextExtraction && IsFinished(j))
            .ToList();
        var extractionSucceeded = finishedExtraction.Count(j => j.Status == ProcessingJobStatus.Succeeded);

        var retried = data.Jobs.Where(j => j.AttemptCount > 1 && IsFinished(j)).ToList();
        var recovered = retried.Count(j => j.Status == ProcessingJobStatus.Succeeded);

        var (modelFields, corrected, rejected, added) = Fields(data);

        var reviewed = data.Findings.Count(s => s != FindingReviewStatus.Open);
        var dismissed = data.Findings.Count(s => s == FindingReviewStatus.Dismissed);

        var attributed = data.Reviews.Where(r => r.UserId is not null).ToList();
        var reviewerDays = attributed.Select(r => (r.UserId, r.CompletedAt.Date)).Distinct().Count();

        return new PilotReportResult(
            data.Versions.Count, completed, average, p95,
            finishedExtraction.Count, extractionSucceeded, Rate(extractionSucceeded, finishedExtraction.Count),
            retried.Count, recovered, Rate(recovered, retried.Count),
            modelFields, corrected, rejected, added, Rate(corrected + rejected, modelFields),
            data.Findings.Count, reviewed, dismissed, Rate(dismissed, reviewed),
            data.Reviews.Count, Rate(attributed.Count, reviewerDays));
    }

    /// <summary>A superseded job was cancelled by a newer version, not failed by the pipeline.</summary>
    private static bool IsFinished(PilotJobRow job)
        => job.Status == ProcessingJobStatus.Succeeded
           || (job.Status == ProcessingJobStatus.Failed && job.LastErrorCode != ProcessingConstants.ErrorCodes.Superseded);

    /// <summary>Upload to the last successful analysis of the version (a reprocessed version counts once, finished last).</summary>
    private static (int Completed, double? Average, double? P95) Completion(PilotDataset data)
    {
        var finishedAt = data.Jobs
            .Where(j => j.Stage == ProcessingStage.Analysis && j.Status == ProcessingJobStatus.Succeeded && j.CompletedAt is not null)
            .GroupBy(j => j.VersionId)
            .ToDictionary(g => g.Key, g => g.Max(j => j.CompletedAt!.Value));
        var seconds = data.Versions
            .Where(v => finishedAt.ContainsKey(v.VersionId))
            .Select(v => Math.Max(0, (finishedAt[v.VersionId] - v.UploadedAt).TotalSeconds))
            .Order()
            .ToList();
        if (seconds.Count == 0)
        {
            return (0, null, null);
        }

        var rank = (int)Math.Ceiling(Percentile * seconds.Count);
        return (seconds.Count, seconds.Average(), seconds[rank - 1]);
    }

    private static (int ModelFields, int Corrected, int Rejected, int Added) Fields(PilotDataset data)
    {
        var modelFields = data.ModelFields.Select(f => (f.VersionId, f.FieldKey)).ToHashSet();
        var lastDecisions = data.Decisions
            .GroupBy(d => (d.VersionId, d.FieldKey))
            .Select(g => (g.Key, Kind: g.MaxBy(d => d.DecidedAt)!.Kind))
            .ToList();
        var onModelFields = lastDecisions.Where(d => modelFields.Contains(d.Key)).ToList();

        return (modelFields.Count,
            onModelFields.Count(d => d.Kind == FieldDecisionKind.Corrected),
            onModelFields.Count(d => d.Kind == FieldDecisionKind.Rejected),
            lastDecisions.Count(d => !modelFields.Contains(d.Key) && d.Kind == FieldDecisionKind.Corrected));
    }

    private static double? Rate(int part, int whole) => whole == 0 ? null : (double)part / whole;
}
