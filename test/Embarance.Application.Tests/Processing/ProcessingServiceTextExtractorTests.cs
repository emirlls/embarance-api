using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Enums;
using NSubstitute;
using Shouldly;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Tracing;
using Xunit;

namespace Embarance.Processing;

/// <summary>The HTTP contract with the processing service, against a stubbed handler.</summary>
public class ProcessingServiceTextExtractorTests
{
    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return await respond(request);
        }
    }

    private static (ProcessingServiceTextExtractor Extractor, StubHandler Handler) Create(
        Func<HttpRequestMessage, Task<HttpResponseMessage>> respond)
    {
        var handler = new StubHandler(respond);
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(ProcessingServiceClient.HttpClientName)
            .Returns(_ => new HttpClient(handler) { BaseAddress = new Uri("http://ai:8000/") });
        var correlation = Substitute.For<ICorrelationIdProvider>();
        correlation.Get().Returns("corr-1");
        return (new ProcessingServiceTextExtractor(new ProcessingServiceClient(factory, correlation)), handler);
    }

    private static Task<HttpResponseMessage> Json(HttpStatusCode status, string json)
        => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

    private static Task<DocumentTextExtraction> ExtractAsync(ProcessingServiceTextExtractor extractor)
        => extractor.ExtractAsync("tutanak.pdf", new MemoryStream("%PDF-1.7"u8.ToArray()), CancellationToken.None);

    [Fact]
    public async Task Sends_the_file_and_reads_pages_lines_and_engine()
    {
        var (extractor, handler) = Create(_ => Json(HttpStatusCode.OK, """
            {"pages":[{"pageNumber":1,"method":"Ocr","text":"RUHSAT","ocrConfidence":0.91,
              "blocks":[{"text":"RUHSAT","x":0.1,"y":0.2,"width":0.3,"height":0.04,"confidence":0.91}]}],
             "warnings":["LowOcrConfidence"],"engine":{"name":"tesseract","version":"5.3.0"}}
            """));

        var result = await ExtractAsync(extractor);

        handler.Request!.RequestUri!.ToString().ShouldBe("http://ai:8000/v1/documents/extract");
        handler.Request.Headers.GetValues("X-Correlation-Id").ShouldHaveSingleItem().ShouldBe("corr-1");
        handler.Body.ShouldContain("filename=tutanak.pdf");
        var page = result.Pages.ShouldHaveSingleItem();
        page.Method.ShouldBe(PageExtractionMethod.Ocr);
        page.OcrConfidence.ShouldBe(0.91);
        page.Blocks.ShouldHaveSingleItem().Width.ShouldBe(0.3);
        result.Warnings.ShouldHaveSingleItem().ShouldBe("LowOcrConfidence");
        (result.EngineName, result.EngineVersion).ShouldBe(("tesseract", "5.3.0"));
    }

    [Theory]
    [InlineData(HttpStatusCode.UnsupportedMediaType, """{"code":"UnsupportedFileType"}""", "UnsupportedFileType")]
    [InlineData(HttpStatusCode.UnprocessableEntity, """{"code":"CorruptFile"}""", "CorruptFile")]
    [InlineData(HttpStatusCode.RequestEntityTooLarge, "not json", "Http413")]
    public async Task A_file_the_service_cannot_read_is_a_permanent_failure(HttpStatusCode status, string body, string code)
    {
        var (extractor, _) = Create(_ => Json(status, body));

        var error = await Should.ThrowAsync<DocumentProcessingException>(() => ExtractAsync(extractor));

        (error.ErrorCode, error.IsTransient).ShouldBe((code, false));
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, ProcessingConstants.ErrorCodes.ServiceUnavailable)]
    [InlineData(HttpStatusCode.InternalServerError, ProcessingConstants.ErrorCodes.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout, ProcessingConstants.ErrorCodes.Timeout)]
    public async Task Server_errors_are_transient(HttpStatusCode status, string code)
    {
        var (extractor, _) = Create(_ => Json(status, "{}"));

        var error = await Should.ThrowAsync<DocumentProcessingException>(() => ExtractAsync(extractor));

        (error.ErrorCode, error.IsTransient).ShouldBe((code, true));
    }

    [Fact]
    public async Task An_unreachable_service_is_transient()
    {
        var (extractor, _) = Create(_ => throw new HttpRequestException("connection refused"));

        var error = await Should.ThrowAsync<DocumentProcessingException>(() => ExtractAsync(extractor));

        (error.ErrorCode, error.IsTransient).ShouldBe((ProcessingConstants.ErrorCodes.ServiceUnavailable, true));
    }

    [Fact]
    public async Task A_timeout_is_transient()
    {
        var (extractor, _) = Create(_ => throw new TaskCanceledException("timeout"));

        var error = await Should.ThrowAsync<DocumentProcessingException>(() => ExtractAsync(extractor));

        (error.ErrorCode, error.IsTransient).ShouldBe((ProcessingConstants.ErrorCodes.Timeout, true));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"pages":[{"pageNumber":0,"text":"x"}],"engine":{"name":"t","version":"1"}}""")]
    [InlineData("""{"warnings":[]}""")]
    public async Task An_answer_that_breaks_the_contract_is_an_invalid_response(string body)
    {
        var (extractor, _) = Create(_ => Json(HttpStatusCode.OK, body));

        var error = await Should.ThrowAsync<DocumentProcessingException>(() => ExtractAsync(extractor));

        error.ErrorCode.ShouldBe(ProcessingConstants.ErrorCodes.InvalidResponse);
    }

    [Fact]
    public void Is_registered_as_the_document_text_extractor()
    {
        // ABP's naming convention does not expose this interface by itself; without it the worker cannot start a job.
        ExposedServiceExplorer.GetExposedServices(typeof(ProcessingServiceTextExtractor))
            .ShouldContain(typeof(IDocumentTextExtractor));
    }
}
