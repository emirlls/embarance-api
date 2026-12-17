using System.Collections.Generic;
using System.Linq;
using Embarance.Enums;

namespace Embarance.Findings.Rules;

/// <summary>A required document category has no active document.</summary>
public class MissingDocumentRule : IClaimRule
{
    /// <summary>An unclassified document may be the missing one, so the finding is less certain while one exists.</summary>
    public const double ConfidenceWithUnclassifiedDocuments = 0.6;

    public IEnumerable<FindingDraft> Evaluate(ClaimAnalysisInput input)
    {
        var active = input.Active.ToList();
        var present = active.Select(d => d.Document.Category).ToHashSet();
        var confidence = active.Any(d => d.Document.Category == DocumentCategory.Unknown) ? ConfidenceWithUnclassifiedDocuments : 1;

        return input.Requirements.Documents
            .Where(r => !present.Contains(r.Category))
            .Select(r => new FindingDraft(FindingKind.MissingDocument, ClaimRuleCodes.MissingDocument, FindingSeverity.High,
                confidence, null, r.Category, string.Empty, []));
    }
}
