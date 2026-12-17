using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using Embarance.Enums;
using Volo.Abp.DependencyInjection;

namespace Embarance.Observability;

/// <summary>
/// Timings and failures of the processing pipeline, on the <see cref="MeterName"/> meter. Tags carry stages, outcomes and
/// error codes only: never tenant, claim or document ids (unbounded) or content.
/// </summary>
public sealed class PipelineMetrics : ISingletonDependency, IDisposable
{
    public const string MeterName = "Embarance";

    public const string StageDuration = "embarance.processing.stage.duration";
    public const string QueueWait = "embarance.processing.queue.wait";
    public const string StageFailures = "embarance.processing.stage.failures";
    public const string ClaimAnalysisDuration = "embarance.claim_analysis.duration";

    private readonly Histogram<double> _stageDuration;
    private readonly Histogram<double> _queueWait;
    private readonly Counter<long> _stageFailures;
    private readonly Histogram<double> _claimAnalysisDuration;

    public Meter Meter { get; } = new(MeterName);

    public PipelineMetrics()
    {
        _stageDuration = Meter.CreateHistogram<double>(StageDuration, "s", "Time a processing stage ran (OCR or model call included).");
        _queueWait = Meter.CreateHistogram<double>(QueueWait, "s", "Time a due processing job waited for a worker.");
        _stageFailures = Meter.CreateCounter<long>(StageFailures, description: "Failed processing attempts; transient ones are retried.");
        _claimAnalysisDuration = Meter.CreateHistogram<double>(ClaimAnalysisDuration, "s", "Time a claim analysis ran, summary included.");
    }

    public void StageWaited(ProcessingStage stage, TimeSpan wait)
        => _queueWait.Record(Math.Max(0, wait.TotalSeconds), new KeyValuePair<string, object?>("stage", stage.ToString()));

    public void StageRan(ProcessingStage stage, TimeSpan duration, bool succeeded)
        => _stageDuration.Record(duration.TotalSeconds,
            new KeyValuePair<string, object?>("stage", stage.ToString()),
            new KeyValuePair<string, object?>("outcome", succeeded ? "succeeded" : "failed"));

    public void StageFailed(ProcessingStage stage, string errorCode, bool isTransient)
        => _stageFailures.Add(1,
            new KeyValuePair<string, object?>("stage", stage.ToString()),
            new KeyValuePair<string, object?>("error_code", errorCode),
            new KeyValuePair<string, object?>("transient", isTransient));

    public void ClaimAnalysisRan(TimeSpan duration, bool completed)
        => _claimAnalysisDuration.Record(duration.TotalSeconds,
            new KeyValuePair<string, object?>("outcome", completed ? "completed" : "failed"));

    public void Dispose() => Meter.Dispose();
}
