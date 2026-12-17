using System;
using System.Collections.Generic;
using System.Linq;
using Embarance.Analysis;
using Embarance.Claims;
using Embarance.Constants;
using Embarance.Documents;
using Embarance.Enums;
using Embarance.Processing;

namespace Embarance.Findings;

/// <summary>Builds a claim with documents and their analyses for rule tests.</summary>
public class ClaimScenario
{
    public static readonly Guid TenantId = Guid.NewGuid();
    private readonly List<DocumentState> _documents = [];

    public ClaimFile Claim { get; }
    public ClaimRequirementSet Requirements { get; } = ClaimRequirementSet.CreateDefault(Guid.NewGuid(), TenantId);

    public ClaimScenario(ClaimDetails? details = null)
    {
        Claim = new ClaimFile(Guid.NewGuid(), TenantId, "CLM-2026-000001", details ?? new ClaimDetails(), ClaimPriority.Normal,
            null, null, DateTime.UtcNow);
    }

    public ClaimAnalysisInput Input => new(Claim, _documents, Requirements);

    /// <summary>An analyzed document whose fields are (key, value, source line).</summary>
    public ClaimDocument Add(DocumentCategory category, params (string Key, string Value, string Source)[] fields)
    {
        var document = NewDocument(category);
        var pages = new List<DocumentPage>
        {
            new(Guid.NewGuid(), TenantId, document.Id, document.CurrentVersion!.Id,
                new ExtractedPage(1, PageExtractionMethod.TextLayer, string.Join("\n", fields.Select(f => f.Source).Append("BELGE")), null, []))
        };
        var result = new DocumentAnalysisResult(new AnalyzedClassification(category.ToString(), 1, ClassificationMethod.Confirmed),
            fields.Select(f => new AnalyzedField(f.Key, f.Value, 1, f.Source, 0.95, ExtractionMethod.Rule, null)).ToList(),
            [], "test", "v1");
        var analysis = new DocumentAnalysis(Guid.NewGuid(), document, document.CurrentVersion.Id, result, pages, category, Guid.NewGuid);
        document.MarkProcessed(document.CurrentVersion.Id, analysis.NeedsReview);
        _documents.Add(new DocumentState(document, analysis));
        return document;
    }

    /// <summary>A document without an analysis (still processing, or failed).</summary>
    public ClaimDocument AddUnanalyzed(DocumentCategory category = DocumentCategory.Unknown)
    {
        var document = NewDocument(category);
        _documents.Add(new DocumentState(document, null));
        return document;
    }

    /// <summary>An analyzed document the model could not classify (nobody chose a category).</summary>
    public ClaimDocument AddUnclassified()
    {
        var document = NewDocument(DocumentCategory.Unknown);
        var pages = new List<DocumentPage>
        {
            new(Guid.NewGuid(), TenantId, document.Id, document.CurrentVersion!.Id,
                new ExtractedPage(1, PageExtractionMethod.TextLayer, "Bir belge metni", null, []))
        };
        var result = new DocumentAnalysisResult(new AnalyzedClassification("Unknown", 0.3, ClassificationMethod.Model), [], [], "test", "v1");
        var analysis = new DocumentAnalysis(Guid.NewGuid(), document, document.CurrentVersion.Id, result, pages, null, Guid.NewGuid);
        document.MarkProcessed(document.CurrentVersion.Id, analysis.NeedsReview);
        _documents.Add(new DocumentState(document, analysis));
        return document;
    }

    public DocumentState StateOf(ClaimDocument document) => _documents.Single(d => d.Document == document);

    /// <summary>A person's decision on a field of <paramref name="document"/>, applied to what the rules see.</summary>
    public FieldDecision Decide(ClaimDocument document, FieldDecisionRequest request, DateTime? at = null)
    {
        var index = _documents.FindIndex(d => d.Document == document);
        var state = _documents[index];
        var decision = FieldDecision.Create(Guid.NewGuid(), state.Document, state.Analysis, state.Decisions, request,
            Guid.NewGuid(), at ?? DateTime.UtcNow);
        _documents[index] = state with { Decisions = [..state.Decisions, decision] };
        return decision;
    }

    public ClaimDocument AddWithAnalysis(DocumentCategory category, string pageText, double? ocrConfidence)
    {
        var document = NewDocument(category);
        var pages = new List<DocumentPage>
        {
            new(Guid.NewGuid(), TenantId, document.Id, document.CurrentVersion!.Id,
                new ExtractedPage(1, ocrConfidence is null ? PageExtractionMethod.TextLayer : PageExtractionMethod.Ocr, pageText, ocrConfidence, []))
        };
        var result = new DocumentAnalysisResult(new AnalyzedClassification(category.ToString(), 1, ClassificationMethod.Confirmed), [], [], "test", "v1");
        _documents.Add(new DocumentState(document, new DocumentAnalysis(Guid.NewGuid(), document, document.CurrentVersion.Id, result, pages, category, Guid.NewGuid)));
        return document;
    }

    private ClaimDocument NewDocument(DocumentCategory category)
    {
        var document = new ClaimDocument(Guid.NewGuid(), TenantId, Claim.Id, category);
        document.AddVersion(Guid.NewGuid(),
            new InspectedFile("belge.pdf", DocumentFileType.Pdf, "application/pdf", 10, Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N")),
            "key", null, DateTime.UtcNow);
        return document;
    }
}
