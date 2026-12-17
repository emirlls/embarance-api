using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Enums;
using Embarance.Fakes;
using Embarance.Findings;
using Embarance.Observability;
using Shouldly;
using Xunit;

namespace Embarance.Processing;

public class PipelineMetricsTests : EmbaranceApplicationTestBase
{
    private readonly MeterListener _listener = new();
    private readonly ConcurrentBag<(string Name, double Value, Dictionary<string, object?> Tags)> _measurements = [];

    private FakeDocumentTextExtractor Extractor => GetRequiredService<FakeDocumentTextExtractor>();
    private FakeDocumentAnalyzer Analyzer => GetRequiredService<FakeDocumentAnalyzer>();
    private DocumentProcessingJobRunner DocumentRunner => GetRequiredService<DocumentProcessingJobRunner>();
    private ClaimAnalysisRunner ClaimRunner => GetRequiredService<ClaimAnalysisRunner>();
    private TestClock Clock => GetRequiredService<TestClock>();

    public PipelineMetricsTests()
    {
        Extractor.Reset();
        Analyzer.Reset();
        GetRequiredService<FakeClaimSummarizer>().Reset();
        Clock.Offset = TimeSpan.Zero;

        var meter = GetRequiredService<PipelineMetrics>().Meter;
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (ReferenceEquals(instrument.Meter, meter))
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };
        _listener.SetMeasurementEventCallback<double>(Record);
        _listener.SetMeasurementEventCallback<long>((i, v, t, s) => Record(i, v, t, s));
        _listener.Start();
    }

    private void Record(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags, object? state)
        => _measurements.Add((instrument.Name, value, tags.ToArray().ToDictionary(t => t.Key, t => t.Value)));

    private List<(string Name, double Value, Dictionary<string, object?> Tags)> Of(string name)
        => _measurements.Where(m => m.Name == name).ToList();

    public override void Dispose()
    {
        _listener.Dispose();
        base.Dispose();
    }

    private async Task RunDocumentJobsAsync()
    {
        while (await DocumentRunner.RunDueJobsAsync() > 0)
        {
        }
    }

    [Fact]
    public async Task Each_stage_reports_how_long_it_waited_and_ran()
    {
        var claim = await CreateClaimAsync();
        await UploadAsync(claim.Id);
        Extractor.Returns(FakeDocumentTextExtractor.OnePage("Plaka: 34 ABC 123"));
        Analyzer.Returns(FakeDocumentAnalyzer.Result(nameof(DocumentCategory.AccidentReport), 0.9,
            FakeDocumentAnalyzer.Field(FieldKeys.PlateNumber, "34 ABC 123", "Plaka: 34 ABC 123")));
        Clock.Offset += TimeSpan.FromSeconds(5);

        await RunDocumentJobsAsync();

        var durations = Of(PipelineMetrics.StageDuration);
        durations.Select(m => (m.Tags["stage"], m.Tags["outcome"])).ShouldBe(
            [(nameof(ProcessingStage.TextExtraction), "succeeded"), (nameof(ProcessingStage.Analysis), "succeeded")],
            ignoreOrder: true);
        durations.ShouldAllBe(m => m.Value >= 0);
        Of(PipelineMetrics.QueueWait).ShouldContain(m =>
            (string)m.Tags["stage"]! == nameof(ProcessingStage.TextExtraction) && m.Value >= 5);
        Of(PipelineMetrics.StageFailures).ShouldBeEmpty();
    }

    [Fact]
    public async Task A_failed_attempt_is_counted_with_its_error_and_whether_it_is_retried()
    {
        var claim = await CreateClaimAsync();
        await UploadAsync(claim.Id);
        Extractor.Throws(ProcessingConstants.ErrorCodes.ServiceUnavailable, isTransient: true);

        await DocumentRunner.RunDueJobsAsync();

        var failure = Of(PipelineMetrics.StageFailures).Single();
        failure.Value.ShouldBe(1);
        (failure.Tags["stage"], failure.Tags["error_code"], failure.Tags["transient"])
            .ShouldBe((nameof(ProcessingStage.TextExtraction), ProcessingConstants.ErrorCodes.ServiceUnavailable, (object?)true));
        Of(PipelineMetrics.StageDuration).Single().Tags["outcome"].ShouldBe("failed");
    }

    [Fact]
    public async Task A_claim_analysis_reports_its_duration()
    {
        var claim = await CreateClaimAsync();
        await UploadAsync(claim.Id);
        Extractor.Returns(FakeDocumentTextExtractor.OnePage("Plaka: 34 ABC 123"));
        Analyzer.Returns(FakeDocumentAnalyzer.Result(nameof(DocumentCategory.AccidentReport), 0.9));
        await RunDocumentJobsAsync();
        Clock.Offset += FindingConstants.AnalysisDelay + TimeSpan.FromSeconds(1);

        while (await ClaimRunner.RunDueAsync() > 0)
        {
        }

        Of(PipelineMetrics.ClaimAnalysisDuration).ShouldContain(m => (string)m.Tags["outcome"]! == "completed");
    }
}
