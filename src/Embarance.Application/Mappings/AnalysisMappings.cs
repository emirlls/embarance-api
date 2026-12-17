using System.Linq;
using Embarance.Analysis;
using Embarance.Documents;
using Embarance.Dtos.Analysis;

namespace Embarance.Mappings;

public static class AnalysisMappings
{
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

    public static ClaimExtractedFieldDto ToClaimFieldDto(this ExtractedField field, DocumentAnalysis analysis,
        ClaimDocument document, DocumentVersion version, bool canViewSensitiveData)
    {
        var dto = Fill(new ClaimExtractedFieldDto(), field, canViewSensitiveData);
        dto.ClaimDocumentId = document.Id;
        dto.DocumentCategory = document.Category;
        dto.AnalysisCategory = analysis.Category;
        dto.CategoryNeedsReview = analysis.CategoryNeedsReview;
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
        dto.Value = masked ? Mask(field.Value) : Visible(field.Value, canViewSensitiveData);
        dto.NormalizedValue = field.NormalizedValue is null ? null
            : masked ? Mask(field.NormalizedValue) : Visible(field.NormalizedValue, canViewSensitiveData);
        dto.Confidence = field.Confidence;
        dto.PageNumber = field.PageNumber;
        // The quote of a sensitive field is the value itself, so it is withheld; other quotes may still hold one.
        dto.SourceText = masked ? null : Visible(field.SourceText, canViewSensitiveData);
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

    /// <summary>A free-text value of any field may still hold a kimlik no (a whole line read as a name).</summary>
    private static string Visible(string value, bool canViewSensitiveData)
        => canViewSensitiveData ? value : SensitiveText.MaskNationalIds(value);

    private static string Mask(string value)
        => SensitiveText.Mask(new string(value.Where(c => !char.IsWhiteSpace(c)).ToArray()));
}
