using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Enums;
using Embarance.Processing;

namespace Embarance.Analysis;

/// <summary>
/// Classifies a document and extracts the fields of its category from its page texts. Implemented by the processing
/// service; its output is a suggestion that <see cref="DocumentAnalysis"/> validates before anything is stored.
/// </summary>
public interface IDocumentAnalyzer
{
    /// <exception cref="DocumentProcessingException">The analysis failed; tells whether retrying can help.</exception>
    Task<DocumentAnalysisResult> AnalyzeAsync(DocumentAnalysisInput input, CancellationToken cancellationToken);
}

public sealed record DocumentAnalysisInput(
    IReadOnlyList<DocumentPage> Pages,
    IReadOnlyDictionary<DocumentCategory, IReadOnlyList<FieldDefinition>> FieldSets,
    DocumentCategory? ConfirmedCategory);

public sealed record DocumentAnalysisResult(
    AnalyzedClassification Classification,
    List<AnalyzedField> Fields,
    IReadOnlyCollection<string> Warnings,
    string ModelName,
    string PromptVersion);

/// <summary>The category name as the service gave it; it is parsed and checked by the domain.</summary>
public sealed record AnalyzedClassification(string Category, double Confidence, ClassificationMethod Method);

public sealed record AnalyzedField(
    string Key,
    string Value,
    int PageNumber,
    string SourceText,
    double Confidence,
    ExtractionMethod Method,
    FieldBox? BoundingBox);
