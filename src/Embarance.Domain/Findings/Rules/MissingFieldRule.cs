using System.Collections.Generic;
using System.Linq;
using Embarance.Enums;

namespace Embarance.Findings.Rules;

/// <summary>
/// A required document is there but none of its documents gives a required field a valid value. Not checked while a
/// document of the category is still being processed, nor when
/// none of them could be read: that is already an unreadable document, not a field per required key.
/// </summary>
public class MissingFieldRule : IClaimRule
{
    public IEnumerable<FindingDraft> Evaluate(ClaimAnalysisInput input)
    {
        foreach (var requirement in input.Requirements.Documents)
        {
            var documents = input.Active.Where(d => d.Document.Category == requirement.Category).ToList();
            var pending = documents.Any(d => d.Analysis is null && d.Document.Status != DocumentStatus.Failed);
            if (documents.Count == 0 || pending)
            {
                continue;
            }

            documents = documents.Where(d => !d.IsUnreadable).ToList();
            if (documents.Count == 0)
            {
                continue;
            }

            var found = documents.Where(d => d.Analysis is not null)
                .SelectMany(d => d.Analysis!.Fields.Where(f => f.NormalizedValue is not null).Select(f => f.Key))
                .ToHashSet();
            var evidence = documents
                .Select(d => new FindingEvidence(d.Document.Id, d.Document.CurrentVersion!.Id, null, null, null, null, d.Document.Category))
                .ToList();

            foreach (var key in requirement.RequiredFields.Where(k => !found.Contains(k)))
            {
                yield return new FindingDraft(FindingKind.MissingField, ClaimRuleCodes.MissingField, FindingSeverity.Medium,
                    1, key, requirement.Category, string.Empty, evidence);
            }
        }
    }
}
