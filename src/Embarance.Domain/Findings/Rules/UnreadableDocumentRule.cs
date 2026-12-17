using System.Collections.Generic;
using System.Linq;
using Embarance.Enums;

namespace Embarance.Findings.Rules;

/// <summary>
/// A document could not be processed, or its text is missing or too poor to rely on. A damage photo has no text to
/// read, so only its failure counts.
/// </summary>
public class UnreadableDocumentRule : IClaimRule
{
    public IEnumerable<FindingDraft> Evaluate(ClaimAnalysisInput input)
        => input.Active
            .Where(d => d.Document.Status == DocumentStatus.Failed
                        || (d.Analysis?.HasPoorText == true && d.Document.Category != DocumentCategory.DamagePhoto))
            .Select(d => new FindingDraft(FindingKind.UnreadableDocument, ClaimRuleCodes.UnreadableDocument, FindingSeverity.Medium,
                1, null, d.Document.Category, d.Document.CurrentVersion!.Id.ToString("N"),
                [new FindingEvidence(d.Document.Id, d.Document.CurrentVersion.Id, null, null, null, null, d.Document.Category)]));
}
