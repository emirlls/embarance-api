using System.Linq;
using Embarance.Analysis;
using Embarance.Documents;
using Embarance.Dtos.Analysis;

namespace Embarance.Mappings;

public static class AnalysisMappings
{
    private const int VisibleTailLength = 4;

    public static DocumentAnalysisDto ToDto(this DocumentAnalysis analysis, int versionNumber, bool canViewSensitiveData) => new()
    {
        Id = analysis.Id,
        ClaimDocumentId = analysis.ClaimDocumentId,
        VersionNumber = versionNumber,
        Category = analysis.Category,
        CategoryConfidence = analysis.CategoryConfidence,
        ClassificationMethod = analysis.ClassificationMethod,
        CategoryNeedsReview = analysis.CategoryNeedsReview,
        NeedsReview = analysis.NeedsReview,
        ModelName = analysis.ModelName,
        PromptVersion = analysis.PromptVersion,
        CreationTime = analysis.CreationTime,
        Fields = analysis.Fields.OrderBy(f => f.PageNumber).ThenBy(f => f.Key)
            .Select(f => Fill(new ExtractedFieldDto(), f, canViewSensitiveData)).ToList()
    };

    public static ClaimExtractedFieldDto ToClaimFieldDto(this ExtractedField field, ClaimDocument document,
        DocumentVersion version, bool canViewSensitiveData)
    {
        var dto = Fill(new ClaimExtractedFieldDto(), field, canViewSensitiveData);
        dto.ClaimDocumentId = document.Id;
        dto.DocumentCategory = document.Category;
        dto.VersionNumber = version.VersionNumber;
        dto.FileName = version.FileName;
        return dto;
    }

    private static T Fill<T>(T dto, ExtractedField field, bool canViewSensitiveData) where T : ExtractedFieldDto
    {
        var masked = field.IsSensitive && !canViewSensitiveData;
        dto.Id = field.Id;
        dto.Key = field.Key;
        dto.Type = field.Type;
        dto.Value = masked ? Mask(field.Value) : field.Value;
        dto.NormalizedValue = masked && field.NormalizedValue is not null ? Mask(field.NormalizedValue) : field.NormalizedValue;
        dto.Confidence = field.Confidence;
        dto.PageNumber = field.PageNumber;
        // The quote holds the whole value, so it is withheld rather than masked.
        dto.SourceText = masked ? null : field.SourceText;
        dto.BoundingBox = field.BoundingBox is { } box
            ? new FieldBoxDto { X = box.X, Y = box.Y, Width = box.Width, Height = box.Height }
            : null;
        dto.Method = field.Method;
        dto.IsSensitive = field.IsSensitive;
        dto.IsMasked = masked;
        dto.NeedsReview = field.NeedsReview;
        dto.ReviewReason = field.ReviewReason;
        return dto;
    }

    private static string Mask(string value)
    {
        var compact = new string(value.Where(c => !char.IsWhiteSpace(c)).ToArray());
        return compact.Length <= VisibleTailLength
            ? new string('*', compact.Length)
            : new string('*', compact.Length - VisibleTailLength) + compact[^VisibleTailLength..];
    }
}
