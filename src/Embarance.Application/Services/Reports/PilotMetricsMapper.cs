using System;
using Embarance.Dtos.Reports;
using Embarance.Reports;

namespace Embarance.Services.Reports;

/// <summary>The pilot report as the API returns it, for one organization or for the platform.</summary>
public static class PilotMetricsMapper
{
    public static PilotMetricsDto ToDto(PilotReportResult r, DateTime from, DateTime to)
        => new()
        {
            From = from,
            To = to,
            DocumentVersionsUploaded = r.DocumentVersionsUploaded,
            DocumentVersionsCompleted = r.DocumentVersionsCompleted,
            AverageCompletionSeconds = r.AverageCompletionSeconds,
            P95CompletionSeconds = r.P95CompletionSeconds,
            TextExtractionFinished = r.TextExtractionFinished,
            TextExtractionSucceeded = r.TextExtractionSucceeded,
            TextExtractionSuccessRate = r.TextExtractionSuccessRate,
            JobsRetried = r.JobsRetried,
            JobsRecoveredByRetry = r.JobsRecoveredByRetry,
            RetryRecoveryRate = r.RetryRecoveryRate,
            ModelFields = r.ModelFields,
            FieldsCorrected = r.FieldsCorrected,
            FieldsRejected = r.FieldsRejected,
            FieldsAddedByReviewers = r.FieldsAddedByReviewers,
            FieldCorrectionRate = r.FieldCorrectionRate,
            FindingsDetected = r.FindingsDetected,
            FindingsReviewed = r.FindingsReviewed,
            FindingsDismissed = r.FindingsDismissed,
            FindingFalsePositiveRate = r.FindingFalsePositiveRate,
            DocumentReviewsCompleted = r.DocumentReviewsCompleted,
            ReviewsPerReviewerDay = r.ReviewsPerReviewerDay,
            NotMeasured =
            [
                PilotMetricsDto.FieldAccuracy, PilotMetricsDto.SourceReferenceAccuracy,
                PilotMetricsDto.MissingDocumentDetection, PilotMetricsDto.ManualReviewTimePerClaim
            ]
        };
}
