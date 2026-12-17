using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Enums;
using Embarance.Processing;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Tracing;

namespace Embarance.Fakes;

/// <summary>Stands in for the processing service: answers with queued results (or errors), a one-page text by default.</summary>
public class FakeDocumentTextExtractor : IDocumentTextExtractor, ISingletonDependency
{
    private readonly ICorrelationIdProvider _correlationIdProvider;

    public FakeDocumentTextExtractor(ICorrelationIdProvider correlationIdProvider)
    {
        _correlationIdProvider = correlationIdProvider;
    }

    /// <summary>The correlation id each call ran under: what the processing service would receive.</summary>
    public ConcurrentQueue<string?> CorrelationIds { get; } = new();

    private readonly ConcurrentQueue<Func<DocumentTextExtraction>> _answers = new();

    public ConcurrentQueue<(string FileName, byte[] Content)> Calls { get; } = new();

    public void Returns(DocumentTextExtraction result) => _answers.Enqueue(() => result);

    public void Throws(string errorCode, bool isTransient)
        => _answers.Enqueue(() => throw new DocumentProcessingException(errorCode, isTransient));

    public void Reset()
    {
        _answers.Clear();
        Calls.Clear();
        CorrelationIds.Clear();
    }

    public async Task<DocumentTextExtraction> ExtractAsync(string fileName, Stream content, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        Calls.Enqueue((fileName, buffer.ToArray()));
        CorrelationIds.Enqueue(_correlationIdProvider.Get());
        return _answers.TryDequeue(out var answer) ? answer() : OnePage("KAZA TESPIT TUTANAGI");
    }

    public static DocumentTextExtraction OnePage(string text, params string[] warnings) => new(
        [new ExtractedPage(1, PageExtractionMethod.TextLayer, text, null, [])],
        warnings,
        "fake",
        "1.0");

    public static DocumentTextExtraction ScannedPage(string text, double confidence) => new(
        [new ExtractedPage(1, PageExtractionMethod.Ocr, text, confidence,
            [new ExtractedTextBlock(text, 0.1, 0.2, 0.5, 0.05, confidence)])],
        new List<string>(),
        "fake",
        "1.0");
}
