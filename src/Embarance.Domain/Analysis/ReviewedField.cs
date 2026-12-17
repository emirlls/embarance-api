using System;
using System.Collections.Generic;
using System.Linq;
using Embarance.Enums;

namespace Embarance.Analysis;

/// <summary>
/// A field as the claim uses it: the model's value, or the newest decision a person made on it. A decided value needs no
/// review and is trusted fully; the page and quote stay those the model read it from.
/// </summary>
public sealed record ReviewedField(
    Guid? ExtractedFieldId,
    string Key,
    FieldType Type,
    string? Value,
    string? NormalizedValue,
    double Confidence,
    int? PageNumber,
    string? SourceText,
    bool IsSensitive,
    FieldReviewReason ReviewReason,
    FieldDecision? Decision)
{
    public bool NeedsReview => Decision is null && ReviewReason != FieldReviewReason.None;

    public bool IsRejected => Decision?.Kind == FieldDecisionKind.Rejected;
}

public static class ReviewedFields
{
    /// <summary>
    /// Every field of the document: the model's (with its newest decision) and those only a person gave. Rejected ones
    /// are included, so a reviewer sees them; the claim rules use <see cref="Usable"/>.
    /// </summary>
    public static IReadOnlyList<ReviewedField> Of(DocumentAnalysis? analysis, IEnumerable<FieldDecision> decisions)
    {
        var latest = decisions
            .GroupBy(d => d.FieldKey)
            .ToDictionary(g => g.Key, g => g.OrderBy(d => d.DecidedAt).Last());
        var read = analysis?.Fields ?? [];

        var fromModel = read.Select(f => latest.TryGetValue(f.Key, out var decision)
            ? Decided(decision, f.Id, f.PageNumber, f.SourceText, f.ReviewReason)
            : new ReviewedField(f.Id, f.Key, f.Type, f.Value, f.NormalizedValue, f.Confidence, f.PageNumber, f.SourceText,
                f.IsSensitive, f.ReviewReason, null));
        var added = latest.Values
            .Where(d => read.All(f => f.Key != d.FieldKey))
            .OrderBy(d => d.DecidedAt)
            .Select(d => Decided(d, null, null, null, FieldReviewReason.None));
        return fromModel.Concat(added).ToList();
    }

    /// <summary>The fields with a valid value the claim may rely on (not rejected).</summary>
    public static IEnumerable<ReviewedField> Usable(this IEnumerable<ReviewedField> fields)
        => fields.Where(f => !f.IsRejected && f.NormalizedValue is not null);

    private static ReviewedField Decided(FieldDecision decision, Guid? fieldId, int? page, string? source, FieldReviewReason reason)
        => new(fieldId, decision.FieldKey, decision.FieldType, decision.Value, decision.NormalizedValue, 1, page, source,
            decision.IsSensitive, reason, decision);
}
