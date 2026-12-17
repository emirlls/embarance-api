using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Enums;
using Embarance.Processing;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Tracing;

namespace Embarance.Fakes;

/// <summary>Stands in for the processing service's analysis: queued answers (or errors); a confident accident report by default.</summary>
public class FakeDocumentAnalyzer : IDocumentAnalyzer, ISingletonDependency
{
    private readonly ICorrelationIdProvider _correlationIdProvider;

    public FakeDocumentAnalyzer(ICorrelationIdProvider correlationIdProvider)
    {
        _correlationIdProvider = correlationIdProvider;
    }

    /// <summary>The correlation id each call ran under: what the processing service would receive.</summary>
    public ConcurrentQueue<string?> CorrelationIds { get; } = new();

    private readonly ConcurrentQueue<Func<DocumentAnalysisResult>> _answers = new();

    public ConcurrentQueue<DocumentAnalysisInput> Calls { get; } = new();

    public void Returns(DocumentAnalysisResult result) => _answers.Enqueue(() => result);

    public void Throws(string errorCode, bool isTransient)
        => _answers.Enqueue(() => throw new DocumentProcessingException(errorCode, isTransient));

    public void Reset()
    {
        _answers.Clear();
        Calls.Clear();
        CorrelationIds.Clear();
    }

    public Task<DocumentAnalysisResult> AnalyzeAsync(DocumentAnalysisInput input, CancellationToken cancellationToken)
    {
        Calls.Enqueue(input);
        CorrelationIds.Enqueue(_correlationIdProvider.Get());
        return Task.FromResult(_answers.TryDequeue(out var answer) ? answer() : Result("AccidentReport", 0.9));
    }

    public static DocumentAnalysisResult Result(string category, double confidence, params AnalyzedField[] fields)
        => new(new AnalyzedClassification(category, confidence, ClassificationMethod.RuleAndModel), [.. fields], [],
            "fake-model", "test-v1");

    public static AnalyzedField Field(string key, string value, string sourceText, double confidence = 0.95,
        ExtractionMethod method = ExtractionMethod.Rule, FieldBox? box = null)
        => new(key, value, 1, sourceText, confidence, method, box);
}
