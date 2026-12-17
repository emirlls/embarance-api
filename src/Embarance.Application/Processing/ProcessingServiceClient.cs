using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Constants;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Tracing;

namespace Embarance.Processing;

/// <summary>
/// Sends requests to the processing service and turns its status codes into <see cref="DocumentProcessingException"/>:
/// 413/415/422 mean the input itself cannot be processed (not retried); timeouts, 5xx and connection errors are transient.
/// </summary>
public class ProcessingServiceClient : ITransientDependency
{
    public const string HttpClientName = "Embarance.Processing";
    private const string CorrelationHeader = "X-Correlation-Id";

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ICorrelationIdProvider _correlationIdProvider;

    public ProcessingServiceClient(IHttpClientFactory httpClientFactory, ICorrelationIdProvider correlationIdProvider)
    {
        _httpClientFactory = httpClientFactory;
        _correlationIdProvider = correlationIdProvider;
    }

    /// <summary>Sends the request and reads the JSON answer; an answer <paramref name="isValid"/> rejects is a transient failure.</summary>
    public async Task<T> SendAsync<T>(HttpRequestMessage request, Func<T, bool> isValid, CancellationToken cancellationToken)
        where T : class
    {
        if (_correlationIdProvider.Get() is { } correlationId)
        {
            request.Headers.TryAddWithoutValidation(CorrelationHeader, correlationId);
        }

        HttpResponseMessage response;
        try
        {
            response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request, cancellationToken);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DocumentProcessingException(ProcessingConstants.ErrorCodes.Timeout, isTransient: true, exception);
        }
        catch (HttpRequestException exception)
        {
            throw new DocumentProcessingException(ProcessingConstants.ErrorCodes.ServiceUnavailable, isTransient: true, exception);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw await ToExceptionAsync(response, cancellationToken);
            }

            T? body;
            try
            {
                body = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
            }
            catch (JsonException exception)
            {
                throw new DocumentProcessingException(ProcessingConstants.ErrorCodes.InvalidResponse, isTransient: true, exception);
            }

            return body is not null && isValid(body)
                ? body
                : throw new DocumentProcessingException(ProcessingConstants.ErrorCodes.InvalidResponse, isTransient: true);
        }
    }

    private static async Task<DocumentProcessingException> ToExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var status = response.StatusCode;
        var isPermanent = status is HttpStatusCode.RequestEntityTooLarge or HttpStatusCode.UnsupportedMediaType
            or HttpStatusCode.UnprocessableEntity;
        if (!isPermanent)
        {
            var code = status is HttpStatusCode.GatewayTimeout or HttpStatusCode.RequestTimeout
                ? ProcessingConstants.ErrorCodes.Timeout
                : status == HttpStatusCode.BadGateway
                    ? ProcessingConstants.ErrorCodes.InvalidResponse
                    : ProcessingConstants.ErrorCodes.ServiceUnavailable;
            return new DocumentProcessingException(code, isTransient: true);
        }

        string? serviceCode = null;
        try
        {
            serviceCode = (await response.Content.ReadFromJsonAsync<ErrorBody>(JsonOptions, cancellationToken))?.Code;
        }
        catch (JsonException)
        {
        }

        return new DocumentProcessingException(
            string.IsNullOrWhiteSpace(serviceCode) ? $"Http{(int)status}" : serviceCode, isTransient: false);
    }

    private sealed record ErrorBody(string? Code);
}
