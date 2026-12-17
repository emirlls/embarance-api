using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Findings;
using Embarance.Processing;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Tracing;

namespace Embarance.Fakes;

/// <summary>Stands in for the processing service's summary: queued answers (or errors); no sentence by default.</summary>
public class FakeClaimSummarizer : IClaimSummarizer, ISingletonDependency
{
    private readonly ICorrelationIdProvider _correlationIdProvider;

    public FakeClaimSummarizer(ICorrelationIdProvider correlationIdProvider)
    {
        _correlationIdProvider = correlationIdProvider;
    }

    /// <summary>The correlation id each call ran under: what the processing service would receive.</summary>
    public ConcurrentQueue<string?> CorrelationIds { get; } = new();

    private readonly ConcurrentQueue<Func<ClaimSummaryResult>> _answers = new();

    public ConcurrentQueue<IReadOnlyList<ClaimFact>> Calls { get; } = new();

    public void Returns(params SummarySentence[] sentences)
        => _answers.Enqueue(() => new ClaimSummaryResult(sentences, "fake-summary", "summary-v1"));

    public void Throws(string errorCode) => _answers.Enqueue(() => throw new DocumentProcessingException(errorCode, isTransient: true));

    public void Reset()
    {
        _answers.Clear();
        Calls.Clear();
        CorrelationIds.Clear();
    }

    public Task<ClaimSummaryResult> SummarizeAsync(IReadOnlyList<ClaimFact> facts, CancellationToken cancellationToken)
    {
        Calls.Enqueue(facts);
        CorrelationIds.Enqueue(_correlationIdProvider.Get());
        return Task.FromResult(_answers.TryDequeue(out var answer) ? answer() : new ClaimSummaryResult([], "fake-summary", "summary-v1"));
    }
}
