using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Enums;
using Volo.Abp.DependencyInjection;

namespace Embarance.Processing;

/// <summary>Reads page texts through the processing service (<c>POST /v1/documents/extract</c>).</summary>
[ExposeServices(typeof(IDocumentTextExtractor), typeof(ProcessingServiceTextExtractor))]
public class ProcessingServiceTextExtractor : IDocumentTextExtractor, ITransientDependency
{
    private const string ExtractPath = "v1/documents/extract";

    private readonly ProcessingServiceClient _client;

    public ProcessingServiceTextExtractor(ProcessingServiceClient client)
    {
        _client = client;
    }

    public async Task<DocumentTextExtraction> ExtractAsync(string fileName, Stream content, CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent();
        var file = new StreamContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);

        using var request = new HttpRequestMessage(HttpMethod.Post, ExtractPath) { Content = form };
        var body = await _client.SendAsync<ResponseBody>(request,
            b => b.Pages is not null && b.Engine is not null && b.Pages.All(p => p.PageNumber >= 1 && p.Text is not null),
            cancellationToken);

        return new DocumentTextExtraction(
            body.Pages!.Select(page => new ExtractedPage(
                page.PageNumber,
                page.Method == "Ocr" ? PageExtractionMethod.Ocr : PageExtractionMethod.TextLayer,
                page.Text!,
                page.OcrConfidence,
                (page.Blocks ?? []).Select(b => new ExtractedTextBlock(b.Text ?? string.Empty, b.X, b.Y, b.Width, b.Height, b.Confidence)).ToList()))
                .ToList(),
            body.Warnings ?? [],
            body.Engine!.Name ?? "unknown",
            body.Engine.Version ?? "unknown");
    }

    private sealed record ResponseBody(List<PageBody>? Pages, List<string>? Warnings, EngineBody? Engine);

    private sealed record PageBody(int PageNumber, string? Method, string? Text, double? OcrConfidence, List<BlockBody>? Blocks);

    private sealed record BlockBody(string? Text, double X, double Y, double Width, double Height, double Confidence);

    private sealed record EngineBody(string? Name, string? Version);
}
