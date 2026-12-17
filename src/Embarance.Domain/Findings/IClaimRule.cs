using System.Collections.Generic;

namespace Embarance.Findings;

/// <summary>
/// One deterministic check of a claim (spec §4.7–4.8). Rules only report what the documents and the claim record say;
/// they never judge the claim. A new check is a new rule.
/// </summary>
public interface IClaimRule
{
    IEnumerable<FindingDraft> Evaluate(ClaimAnalysisInput input);
}
