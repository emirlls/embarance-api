using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Enums;
using Volo.Abp.DependencyInjection;

namespace Embarance.Processing;

/// <summary>
/// Classifies a document and extracts its fields through the processing service (<c>POST /v1/documents/analyze</c>).
/// The answer is a suggestion: <see cref="DocumentAnalysis"/> checks it before anything is stored.
/// </summary>
[ExposeServices(typeof(IDocumentAnalyzer), typeof(ProcessingServiceDocumentAnalyzer))]
public class ProcessingServiceDocumentAnalyzer : IDocumentAnalyzer, ITransientDependency
{
    private const string AnalyzePath = "v1/documents/analyze";

    private readonly ProcessingServiceClient _client;

    public ProcessingServiceDocumentAnalyzer(ProcessingServiceClient client)
    {
        _client = client;
    }

    public async Task<DocumentAnalysisResult> AnalyzeAsync(DocumentAnalysisInput input, CancellationToken cancellationToken)
    {
        var payload = new RequestBody(
            input.Pages.Select(p => new PageBody(p.PageNumber, p.Text,
                p.Blocks.Select(b => new BlockBody(b.Text, b.X, b.Y, b.Width, b.Height, b.Confidence)).ToList())).ToList(),
            input.FieldSets.Select(set => new FieldSetBody(set.Key.ToString(),
                set.Value.Select(f => new FieldBody(f.Key, f.Type.ToString(), f.Description)).ToList())).ToList(),
            input.ConfirmedCategory?.ToString());

        using var request = new HttpRequestMessage(HttpMethod.Post, AnalyzePath)
        {
            Content = JsonContent.Create(payload, options: ProcessingServiceClient.JsonOptions)
        };
        var body = await _client.SendAsync<ResponseBody>(request, IsValid, cancellationToken);

        return new DocumentAnalysisResult(
            new AnalyzedClassification(body.Classification!.Category!, body.Classification.Confidence,
                Enum.TryParse<ClassificationMethod>(body.Classification.Method, out var method) ? method : ClassificationMethod.None),
            body.Fields!.Select(f => new AnalyzedField(f.Key!, f.Value!, f.PageNumber, f.SourceText!, f.Confidence,
                f.Method == "Model" ? ExtractionMethod.Model : ExtractionMethod.Rule,
                f.BoundingBox is { } box ? new FieldBox(box.X, box.Y, box.Width, box.Height) : null)).ToList(),
            body.Warnings ?? [],
            body.Model?.Name ?? "unknown",
            body.Model?.PromptVersion ?? "unknown");
    }

    private static bool IsValid(ResponseBody body)
        => body.Classification?.Category is not null
           && body.Fields is not null
           && body.Fields.All(f => f.Key is not null && f.Value is not null && f.SourceText is not null && f.PageNumber >= 1);

    private sealed record RequestBody(List<PageBody> Pages, List<FieldSetBody> FieldSets, string? ConfirmedCategory);

    private sealed record PageBody(int PageNumber, string Text, List<BlockBody> Blocks);

    private sealed record BlockBody(string Text, double X, double Y, double Width, double Height, double Confidence);

    private sealed record FieldSetBody(string Category, List<FieldBody> Fields);

    private sealed record FieldBody(string Key, string Type, string Description);

    private sealed record ResponseBody(ClassificationBody? Classification, List<FieldResultBody>? Fields, List<string>? Warnings, ModelBody? Model);

    private sealed record ClassificationBody(string? Category, double Confidence, string? Method);

    private sealed record FieldResultBody(string? Key, string? Value, int PageNumber, string? SourceText, double Confidence,
        string? Method, BoxBody? BoundingBox);

    private sealed record BoxBody(double X, double Y, double Width, double Height);

    private sealed record ModelBody(string? Name, string? PromptVersion);
}
