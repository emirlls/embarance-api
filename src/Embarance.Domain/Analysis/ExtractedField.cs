using System;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Embarance.Analysis;

/// <summary>
/// One value read from a document, with its source (page, quoted text, position) and why it may need review.
/// Immutable: a person's correction (Faz 6) is stored next to it, never over it.
/// </summary>
public class ExtractedField : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid DocumentAnalysisId { get; private set; }
    public string Key { get; private set; } = default!;
    public FieldType Type { get; private set; }
    public string Value { get; private set; } = default!;

    /// <summary>The comparable form (2026-11-14, 34ABC123, 12450.75); <c>null</c> when the value is not valid.</summary>
    public string? NormalizedValue { get; private set; }

    public double Confidence { get; private set; }
    public int PageNumber { get; private set; }
    public string SourceText { get; private set; } = default!;
    public FieldBox? BoundingBox { get; private set; }
    public ExtractionMethod Method { get; private set; }
    public bool IsSensitive { get; private set; }
    public FieldReviewReason ReviewReason { get; private set; }

    public bool NeedsReview => ReviewReason != FieldReviewReason.None;

    protected ExtractedField()
    {
    }

    internal ExtractedField(Guid id, Guid? tenantId, Guid documentAnalysisId, Analysis.FieldDefinition definition,
        AnalyzedField field, bool sourceFound) : base(id)
    {
        TenantId = tenantId;
        DocumentAnalysisId = documentAnalysisId;
        Key = definition.Key;
        Type = definition.Type;
        IsSensitive = definition.IsSensitive;
        Value = Truncate(field.Value.Trim(), ProcessingConstants.FieldValueMaxLength);
        NormalizedValue = FieldValueNormalizer.Normalize(definition.Type, Value) is { } normalized
            ? Truncate(normalized, ProcessingConstants.FieldValueMaxLength)
            : null;
        Confidence = Math.Clamp(field.Confidence, 0, 1);
        PageNumber = field.PageNumber;
        SourceText = Truncate(field.SourceText.Trim(), ProcessingConstants.SourceTextMaxLength);
        BoundingBox = field.BoundingBox is { } box ? OnPage(box) : null;
        Method = field.Method;
        ReviewReason = !sourceFound ? FieldReviewReason.SourceNotFound
            : NormalizedValue is null ? FieldReviewReason.InvalidValue
            : Confidence < ProcessingConstants.FieldReviewThreshold ? FieldReviewReason.LowConfidence
            : FieldReviewReason.None;
    }

    /// <summary>Keeps a box inside its page (0..1), whatever the service sent.</summary>
    private static FieldBox OnPage(FieldBox box)
    {
        var x = Math.Clamp(box.X, 0, 1);
        var y = Math.Clamp(box.Y, 0, 1);
        return new FieldBox(x, y, Math.Clamp(box.Width, 0, 1 - x), Math.Clamp(box.Height, 0, 1 - y));
    }

    private static string Truncate(string value, int maxLength) => value.Length <= maxLength ? value : value[..maxLength];
}
