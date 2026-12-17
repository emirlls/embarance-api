using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Enums;

namespace Embarance.Findings.Rules;

/// <summary>
/// The same identifying value differs between documents, or from what was entered on the claim. Plate, chassis and
/// policy numbers identify the vehicle and the contract (high); a different date is often a typo (medium).
/// </summary>
public class ValueMismatchRule : IClaimRule
{
    private static readonly IReadOnlyDictionary<string, FindingSeverity> Compared = new Dictionary<string, FindingSeverity>
    {
        [FieldKeys.PlateNumber] = FindingSeverity.High,
        [FieldKeys.ChassisNumber] = FindingSeverity.High,
        [FieldKeys.PolicyNumber] = FindingSeverity.High,
        [FieldKeys.IncidentDate] = FindingSeverity.Medium
    };

    public IEnumerable<FindingDraft> Evaluate(ClaimAnalysisInput input)
    {
        var fields = input.ValidFields.ToList();
        foreach (var (key, severity) in Compared)
        {
            var observations = fields.Where(x => x.Field.Key == key)
                .Select(x => Observation.FromField(x.State, x.Field, Comparable(key, x.Field.NormalizedValue!)))
                .ToList();
            if (ClaimRecordValue(input, key) is { } recorded)
            {
                observations.Add(Observation.FromClaimRecord(Comparable(key, recorded), recorded));
            }

            if (Observations.Difference(observations, ClaimRuleCodes.ValueMismatch, key, severity) is { } finding)
            {
                yield return finding;
            }
        }
    }

    private static string? ClaimRecordValue(ClaimAnalysisInput input, string key) => key switch
    {
        FieldKeys.PlateNumber => FieldValueNormalizer.Normalize(FieldType.PlateNumber, input.Claim.PlateNumber),
        FieldKeys.PolicyNumber => FieldValueNormalizer.Normalize(FieldType.Identifier, input.Claim.PolicyNumber),
        // Stored in UTC: a local midnight is the evening before in UTC, so the date is read in the claims' time zone.
        FieldKeys.IncidentDate => (input.Claim.IncidentDate + FindingConstants.ClaimTimeZoneOffset)?.ToString("yyyy-MM-dd",
            CultureInfo.InvariantCulture),
        _ => null
    };

    /// <summary>Policy numbers are written with spaces, dashes or slashes at will: only letters and digits are compared.</summary>
    private static string Comparable(string key, string value)
        => key == FieldKeys.PolicyNumber ? new string(value.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant() : value;
}
