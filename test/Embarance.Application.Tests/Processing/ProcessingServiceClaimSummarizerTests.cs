using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Findings;
using NSubstitute;
using Shouldly;
using Volo.Abp.Tracing;
using Xunit;

namespace Embarance.Processing;

/// <summary>The summary contract with the processing service, against a stubbed handler.</summary>
public class ProcessingServiceClaimSummarizerTests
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

    private static (ProcessingServiceClaimSummarizer Summarizer, StubHandler Handler) Create(HttpStatusCode status, string json)
    {
        var handler = new StubHandler(status, json);
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(ProcessingServiceClient.HttpClientName)
            .Returns(_ => new HttpClient(handler) { BaseAddress = new Uri("http://ai:8000/") });
        return (new ProcessingServiceClaimSummarizer(new ProcessingServiceClient(factory, Substitute.For<ICorrelationIdProvider>())), handler);
    }

    private static readonly ClaimFact[] Facts =
        [new("f1", "IncidentDate", "14.11.2026", "2026-11-14", [new FindingEvidence(Guid.NewGuid(), null, null, 1, "Tarih: 14.11.2026", "14.11.2026", null)])];

    [Fact]
    public async Task Sends_only_the_facts_and_reads_the_sentences()
    {
        var (summarizer, handler) = Create(HttpStatusCode.OK, """
            {"sentences":[{"text":"Kaza 14.11.2026 tarihinde oldu.","factIds":["f1",null]},{"text":null,"factIds":["f1"]}],
             "model":{"name":"qwen3:1.7b","promptVersion":"claim-summary-v1"}}
            """);

        var result = await summarizer.SummarizeAsync(Facts, CancellationToken.None);

        handler.Request!.RequestUri!.AbsolutePath.ShouldBe("/v1/claims/summarize");
        handler.Body.ShouldBe("""{"facts":[{"id":"f1","key":"IncidentDate","value":"14.11.2026"}]}""");
        var sentence = result.Sentences.ShouldHaveSingleItem();
        (sentence.Text, sentence.FactIds.Count).ShouldBe(("Kaza 14.11.2026 tarihinde oldu.", 1));
        (result.ModelName, result.PromptVersion).ShouldBe(("qwen3:1.7b", "claim-summary-v1"));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadGateway, ProcessingConstants.ErrorCodes.InvalidResponse)]
    [InlineData(HttpStatusCode.ServiceUnavailable, ProcessingConstants.ErrorCodes.ServiceUnavailable)]
    public async Task A_failing_service_is_a_processing_error(HttpStatusCode status, string errorCode)
    {
        var (summarizer, _) = Create(status, "{}");

        (await Should.ThrowAsync<DocumentProcessingException>(() => summarizer.SummarizeAsync(Facts, CancellationToken.None)))
            .ErrorCode.ShouldBe(errorCode);
    }
}
