using System.Collections.Generic;
using System.Linq;
using Embarance.Analysis;
using Embarance.Enums;

namespace Embarance.Findings.Rules;

/// <summary>
/// The registered owner is not the insured person of the policy or the claim. Often legitimate (a family car, a lease),
/// so it is low: it asks for a look, not for action. Driver names are not compared: anyone may drive.
/// </summary>
public class OwnerMismatchRule : IClaimRule
{
    private static readonly DocumentCategory[] Sources = [DocumentCategory.VehicleRegistration, DocumentCategory.PolicyDocument];

    public IEnumerable<FindingDraft> Evaluate(ClaimAnalysisInput input)
    {
        var observations = input.ValidFields
            .Where(x => x.Field.Key == FieldKeys.FullName && Sources.Contains(x.State.Document.Category))
            .Select(x => Observation.FromField(x.State, x.Field, TextFold.FoldName(x.Field.NormalizedValue!)))
            .ToList();
        if (observations.All(o => o.Evidence.Category != DocumentCategory.VehicleRegistration))
        {
            return [];
        }

        if (!string.IsNullOrWhiteSpace(input.Claim.InsuredName))
        {
            observations.Add(Observation.FromClaimRecord(TextFold.FoldName(input.Claim.InsuredName), input.Claim.InsuredName.Trim()));
        }

        return Observations.Difference(observations, ClaimRuleCodes.OwnerMismatch, FieldKeys.FullName, FindingSeverity.Low)
            is { } finding ? [finding] : [];
    }
}
