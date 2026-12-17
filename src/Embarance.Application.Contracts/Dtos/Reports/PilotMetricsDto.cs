using System;
using System.Collections.Generic;

namespace Embarance.Dtos.Reports;

/// <summary>
/// Baseline measures for the pilot (spec §17). Rates are 0–1 and <c>null</c> when nothing was measured; durations are
/// in seconds. No targets: they are agreed with the customer after the baseline.
/// </summary>
public class PilotMetricsDto
{
    public const string FieldAccuracy = "FieldAccuracy";
    public const string SourceReferenceAccuracy = "SourceReferenceAccuracy";
    public const string MissingDocumentDetection = "MissingDocumentDetection";
    public const string ManualReviewTimePerClaim = "ManualReviewTimePerClaim";

    public DateTime From { get; set; }
    public DateTime To { get; set; }

    public int DocumentVersionsUploaded { get; set; }

    /// <summary>Versions whose analysis finished; completion runs from upload to the last successful analysis.</summary>
    public int DocumentVersionsCompleted { get; set; }
    public double? AverageCompletionSeconds { get; set; }
    public double? P95CompletionSeconds { get; set; }

    public int TextExtractionFinished { get; set; }
    public int TextExtractionSucceeded { get; set; }
    public double? TextExtractionSuccessRate { get; set; }

    /// <summary>Finished jobs that needed more than one attempt, and how many of them succeeded in the end.</summary>
    public int JobsRetried { get; set; }
    public int JobsRecoveredByRetry { get; set; }
    public double? RetryRecoveryRate { get; set; }

    /// <summary>Fields the model read; corrected or rejected by their last decision.</summary>
    public int ModelFields { get; set; }
    public int FieldsCorrected { get; set; }
    public int FieldsRejected { get; set; }
    public int FieldsAddedByReviewers { get; set; }
    public double? FieldCorrectionRate { get; set; }

    /// <summary>Dismissed among reviewed findings.</summary>
    public int FindingsDetected { get; set; }
    public int FindingsReviewed { get; set; }
    public int FindingsDismissed { get; set; }
    public double? FindingFalsePositiveRate { get; set; }

    public int DocumentReviewsCompleted { get; set; }
    public double? ReviewsPerReviewerDay { get; set; }

    /// <summary>Spec measures these records cannot answer: they need a labelled evaluation set or time tracking.</summary>
    public List<string> NotMeasured { get; set; } = [];
}
