using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Tracing;

namespace Embarance.Processing;

/// <summary>
/// Calls the processing service (<c>POST /v1/documents/extract</c>). Its status codes are the contract:
/// 413/415/422 mean the file itself cannot be read (not retried); timeouts, 5xx and connection errors are transient.
/// </summary>
[ExposeServices(typeof(IDocumentTextExtractor), typeof(ProcessingServiceTextExtractor))]
public class ProcessingServiceTextExtractor : IDocumentTextExtractor, ITransientDependency
{
    public const string HttpClientName = "Embarance.Processing";
    private const string ExtractPath = "v1/documents/extract";
    private const string CorrelationHeader = "X-Correlation-Id";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ICorrelationIdProvider _correlationIdProvider;

    public ProcessingServiceTextExtractor(IHttpClientFactory httpClientFactory, ICorrelationIdProvider correlationIdProvider)
    {
        _httpClientFactory = httpClientFactory;
        _correlationIdProvider = correlationIdProvider;
    }

    public async Task<DocumentTextExtraction> ExtractAsync(string fileName, Stream content, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        using var form = new MultipartFormDataContent();
        var file = new StreamContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);

        using var request = new HttpRequestMessage(HttpMethod.Post, ExtractPath) { Content = form };
        if (_correlationIdProvider.Get() is { } correlationId)
        {
            request.Headers.TryAddWithoutValidation(CorrelationHeader, correlationId);
        }

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DocumentExtractionException(ProcessingConstants.ErrorCodes.Timeout, isTransient: true, exception);
        }
        catch (HttpRequestException exception)
        {
            throw new DocumentExtractionException(ProcessingConstants.ErrorCodes.ServiceUnavailable, isTransient: true, exception);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw await ToExceptionAsync(response, cancellationToken);
            }

            return await ReadResultAsync(response, cancellationToken);
        }
    }

    private static async Task<DocumentExtractionException> ToExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var status = response.StatusCode;
        var isPermanent = status is HttpStatusCode.RequestEntityTooLarge or HttpStatusCode.UnsupportedMediaType
            or HttpStatusCode.UnprocessableEntity;
        if (!isPermanent)
        {
            var code = status == HttpStatusCode.GatewayTimeout || status == HttpStatusCode.RequestTimeout
                ? ProcessingConstants.ErrorCodes.Timeout
                : ProcessingConstants.ErrorCodes.ServiceUnavailable;
            return new DocumentExtractionException(code, isTransient: true);
        }

        string? serviceCode = null;
        try
        {
            serviceCode = (await response.Content.ReadFromJsonAsync<ErrorBody>(JsonOptions, cancellationToken))?.Code;
        }
        catch (JsonException)
        {
        }

        return new DocumentExtractionException(
            string.IsNullOrWhiteSpace(serviceCode) ? $"Http{(int)status}" : serviceCode, isTransient: false);
    }

    private static async Task<DocumentTextExtraction> ReadResultAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        ResponseBody? body;
        try
        {
            body = await response.Content.ReadFromJsonAsync<ResponseBody>(JsonOptions, cancellationToken);
        }
        catch (JsonException exception)
        {
            throw new DocumentExtractionException(ProcessingConstants.ErrorCodes.InvalidResponse, isTransient: true, exception);
        }

        if (body?.Pages is null || body.Engine is null || body.Pages.Any(p => p.PageNumber < 1 || p.Text is null))
        {
            throw new DocumentExtractionException(ProcessingConstants.ErrorCodes.InvalidResponse, isTransient: true);
        }

        return new DocumentTextExtraction(
            body.Pages.Select(page => new ExtractedPage(
                page.PageNumber,
                page.Method == "Ocr" ? PageExtractionMethod.Ocr : PageExtractionMethod.TextLayer,
                page.Text!,
                page.OcrConfidence,
                (page.Blocks ?? []).Select(b => new ExtractedTextBlock(b.Text ?? string.Empty, b.X, b.Y, b.Width, b.Height, b.Confidence)).ToList()))
                .ToList(),
            body.Warnings ?? [],
            body.Engine.Name ?? "unknown",
            body.Engine.Version ?? "unknown");
    }

    private sealed record ErrorBody(string? Code);

    private sealed record ResponseBody(List<PageBody>? Pages, List<string>? Warnings, EngineBody? Engine);

    private sealed record PageBody(int PageNumber, string? Method, string? Text, double? OcrConfidence, List<BlockBody>? Blocks);

    private sealed record BlockBody(string? Text, double X, double Y, double Width, double Height, double Confidence);

    private sealed record EngineBody(string? Name, string? Version);
}
