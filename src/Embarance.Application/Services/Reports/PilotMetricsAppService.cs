using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Reports;
using Embarance.Permissions.Reports;
using Embarance.Reports;
using Microsoft.AspNetCore.Authorization;

namespace Embarance.Services.Reports;

[Authorize(ReportPermissions.Default)]
public class PilotMetricsAppService : EmbaranceAppService, IPilotMetricsAppService
{
    private readonly IPilotDataReader _reader;

    public PilotMetricsAppService(IPilotDataReader reader)
    {
        _reader = reader;
    }

    public async Task<PilotMetricsDto> GetAsync(PilotMetricsInput input, CancellationToken cancellationToken = default)
    {
        var data = await _reader.ReadAsync(input.From, input.To, cancellationToken);
        var r = PilotReport.Calculate(data);
        return new PilotMetricsDto
        {
            From = input.From,
            To = input.To,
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
}
