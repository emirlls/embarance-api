using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Enums;
using NSubstitute;
using Shouldly;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Tracing;
using Xunit;

namespace Embarance.Processing;

/// <summary>The analysis contract with the processing service, against a stubbed handler.</summary>
public class ProcessingServiceDocumentAnalyzerTests
{
    private sealed class StubHandler(HttpStatusCode status, string json) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }

    private static (ProcessingServiceDocumentAnalyzer Analyzer, StubHandler Handler) Create(HttpStatusCode status, string json)
    {
        var handler = new StubHandler(status, json);
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(ProcessingServiceClient.HttpClientName)
            .Returns(_ => new HttpClient(handler) { BaseAddress = new Uri("http://ai:8000/") });
        return (new ProcessingServiceDocumentAnalyzer(new ProcessingServiceClient(factory, Substitute.For<ICorrelationIdProvider>())), handler);
    }

    private static DocumentAnalysisInput Input(DocumentCategory? confirmed = null)
    {
        var page = new DocumentPage(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new ExtractedPage(1, PageExtractionMethod.Ocr, "Plaka: 34 ABC 123", 0.9,
                [new ExtractedTextBlock("Plaka: 34 ABC 123", 0.1, 0.2, 0.3, 0.04, 0.9)]));
        var schemas = new Dictionary<DocumentCategory, IReadOnlyList<FieldDefinition>>
        {
            [DocumentCategory.Invoice] = DocumentFieldSchemas.For(DocumentCategory.Invoice)
        };
        return new DocumentAnalysisInput([page], schemas, confirmed);
    }

    [Fact]
    public async Task Sends_pages_and_field_schemas_and_reads_the_result()
    {
        var (analyzer, handler) = Create(HttpStatusCode.OK, """
            {"classification":{"category":"AccidentReport","confidence":0.9,"method":"RuleAndModel"},
             "fields":[{"key":"PlateNumber","value":"34 ABC 123","pageNumber":1,"sourceText":"Plaka: 34 ABC 123",
                        "confidence":0.95,"method":"Rule","boundingBox":{"x":0.1,"y":0.2,"width":0.3,"height":0.04}},
                       {"key":"IncidentLocation","value":"Moda","pageNumber":1,"sourceText":"Moda","confidence":0.6,"method":"Model"}],
             "warnings":["UngroundedValueDropped"],"model":{"name":"qwen3:1.7b","promptVersion":"document-analysis-v1"}}
            """);

        var result = await analyzer.AnalyzeAsync(Input(DocumentCategory.Invoice), CancellationToken.None);

        handler.Request!.RequestUri!.ToString().ShouldBe("http://ai:8000/v1/documents/analyze");
        handler.Body.ShouldContain("\"confirmedCategory\":\"Invoice\"");
        handler.Body.ShouldContain("\"type\":\"Money\"");
        handler.Body.ShouldContain("\"blocks\":[{\"text\":\"Plaka: 34 ABC 123\"");
        (result.Classification.Category, result.Classification.Method).ShouldBe(("AccidentReport", ClassificationMethod.RuleAndModel));
        result.Fields[0].BoundingBox.ShouldBe(new FieldBox(0.1, 0.2, 0.3, 0.04));
        (result.Fields[1].Method, result.Fields[1].BoundingBox).ShouldBe((ExtractionMethod.Model, null));
        (result.ModelName, result.PromptVersion).ShouldBe(("qwen3:1.7b", "document-analysis-v1"));
        result.Warnings.ShouldHaveSingleItem().ShouldBe("UngroundedValueDropped");
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, ProcessingConstants.ErrorCodes.ServiceUnavailable, true)]
    [InlineData(HttpStatusCode.GatewayTimeout, ProcessingConstants.ErrorCodes.Timeout, true)]
    [InlineData(HttpStatusCode.BadGateway, ProcessingConstants.ErrorCodes.InvalidResponse, true)]
    [InlineData(HttpStatusCode.RequestEntityTooLarge, "TextTooLong", false)]
    public async Task Service_errors_keep_their_meaning(HttpStatusCode status, string code, bool isTransient)
    {
        var (analyzer, _) = Create(status, """{"code":"TextTooLong"}""");

        var error = await Should.ThrowAsync<DocumentProcessingException>(() => analyzer.AnalyzeAsync(Input(), CancellationToken.None));

        (error.ErrorCode, error.IsTransient).ShouldBe((code, isTransient));
    }

    [Theory]
    [InlineData("""{"fields":[]}""")]
    [InlineData("""{"classification":{"category":"Invoice","confidence":0.9},"fields":[{"key":"X","value":"1","pageNumber":0,"sourceText":"1"}]}""")]
    public async Task An_incomplete_answer_is_a_transient_invalid_response(string json)
    {
        var (analyzer, _) = Create(HttpStatusCode.OK, json);

        var error = await Should.ThrowAsync<DocumentProcessingException>(() => analyzer.AnalyzeAsync(Input(), CancellationToken.None));

        (error.ErrorCode, error.IsTransient).ShouldBe((ProcessingConstants.ErrorCodes.InvalidResponse, true));
    }

    [Fact]
    public void Is_registered_as_the_document_analyzer()
    {
        ExposedServiceExplorer.GetExposedServices(typeof(ProcessingServiceDocumentAnalyzer)).ShouldContain(typeof(IDocumentAnalyzer));
        ExposedServiceExplorer.GetExposedServices(typeof(AnalysisStep)).ShouldContain(typeof(IDocumentProcessingStep));
        ExposedServiceExplorer.GetExposedServices(typeof(TextExtractionStep)).ShouldContain(typeof(IDocumentProcessingStep));
    }
}
