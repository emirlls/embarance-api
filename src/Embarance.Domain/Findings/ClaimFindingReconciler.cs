using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp.DependencyInjection;

namespace Embarance.Findings;

/// <summary>Matches a new analysis's drafts with the claim's stored findings by fingerprint.</summary>
public class ClaimFindingReconciler : ITransientDependency
{
    /// <returns>Every finding of the claim: the stored ones (refreshed or retired) and the new ones.</returns>
    public List<ClaimFinding> Reconcile(Guid tenantId, Guid claimFileId, List<ClaimFinding> existing,
        IEnumerable<FindingDraft> drafts, Func<Guid> newId, DateTime now)
    {
        var byFingerprint = existing.ToDictionary(f => f.Fingerprint);
        var produced = new HashSet<string>();
        var result = new List<ClaimFinding>(existing);

        foreach (var draft in drafts.DistinctBy(d => d.Fingerprint))
        {
            produced.Add(draft.Fingerprint);
            if (byFingerprint.TryGetValue(draft.Fingerprint, out var finding))
            {
                finding.Refresh(draft);
            }
            else
            {
                result.Add(new ClaimFinding(newId(), tenantId, claimFileId, draft, now));
            }
        }

        foreach (var gone in existing.Where(f => !produced.Contains(f.Fingerprint)))
        {
            gone.Retire(now);
        }

        return result;
    }
}
