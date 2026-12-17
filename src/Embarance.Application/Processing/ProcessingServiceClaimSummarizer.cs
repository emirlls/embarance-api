using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Findings;
using Volo.Abp.DependencyInjection;

namespace Embarance.Processing;

/// <summary>
/// Writes the incident summary through the processing service (<c>POST /v1/claims/summarize</c>). Only the facts go out
/// (no names, no identity numbers); <see cref="ClaimNarrative.Validate"/> checks every sentence that comes back.
/// </summary>
[ExposeServices(typeof(IClaimSummarizer), typeof(ProcessingServiceClaimSummarizer))]
public class ProcessingServiceClaimSummarizer : IClaimSummarizer, ITransientDependency
{
    private const string SummarizePath = "v1/claims/summarize";

    private readonly ProcessingServiceClient _client;

    public ProcessingServiceClaimSummarizer(ProcessingServiceClient client)
    {
        _client = client;
    }

    public async Task<ClaimSummaryResult> SummarizeAsync(IReadOnlyList<ClaimFact> facts, CancellationToken cancellationToken)
    {
        var payload = new RequestBody(facts.Select(f => new FactBody(f.Id, f.Key, f.Value)).ToList());
        using var request = new HttpRequestMessage(HttpMethod.Post, SummarizePath)
        {
            Content = JsonContent.Create(payload, options: ProcessingServiceClient.JsonOptions)
        };
        var body = await _client.SendAsync<ResponseBody>(request, b => b.Sentences is not null, cancellationToken);

        return new ClaimSummaryResult(
            body.Sentences!.Where(s => s.Text is not null)
                .Select(s => new SummarySentence(s.Text!, s.FactIds?.Where(id => id is not null).Select(id => id!).ToList() ?? []))
                .ToList(),
            body.Model?.Name ?? "unknown",
            body.Model?.PromptVersion ?? "unknown");
    }

    private sealed record RequestBody(List<FactBody> Facts);

    private sealed record FactBody(string Id, string Key, string Value);

    private sealed record ResponseBody(List<SentenceBody>? Sentences, ModelBody? Model);

    private sealed record SentenceBody(string? Text, List<string?>? FactIds);

    private sealed record ModelBody(string? Name, string? PromptVersion);
}
