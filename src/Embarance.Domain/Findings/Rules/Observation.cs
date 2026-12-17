using System.Collections.Generic;
using System.Linq;
using Embarance.Analysis;
using Embarance.Enums;

namespace Embarance.Findings.Rules;

/// <summary>A value as one source states it: a document field or the claim record. Compared by <see cref="Key"/>.</summary>
internal sealed record Observation(string Key, FindingEvidence Evidence, double? Confidence)
{
    public static Observation FromField(DocumentState state, ReviewedField field, string? key = null)
        => new(key ?? field.NormalizedValue!,
            new FindingEvidence(state.Document.Id, state.Document.CurrentVersion!.Id, field.ExtractedFieldId, field.PageNumber,
                field.SourceText, field.NormalizedValue, state.Document.Category),
            field.Confidence);

    public static Observation FromClaimRecord(string key, string value)
        => new(key, new FindingEvidence(null, null, null, null, null, value, null), null);
}

internal static class Observations
{
    /// <summary>A difference when the sources give more than one value; confidence is that of the weakest document value.</summary>
    public static FindingDraft? Difference(IReadOnlyCollection<Observation> observations, string ruleCode, string? fieldKey,
        FindingSeverity severity, string subjectPrefix = "")
    {
        var values = observations.Select(o => o.Key).Distinct().OrderBy(v => v, System.StringComparer.Ordinal).ToList();
        if (values.Count < 2)
        {
            return null;
        }

        var confidence = observations.Where(o => o.Confidence is not null).Select(o => o.Confidence!.Value).DefaultIfEmpty(1).Min();
        return new FindingDraft(FindingKind.Inconsistency, ruleCode, severity, confidence, fieldKey, null,
            subjectPrefix + string.Join("|", values), observations.Select(o => o.Evidence).ToList());
    }
}
