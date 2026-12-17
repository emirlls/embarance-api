using System.Collections.Generic;
using System.Linq;
using Embarance.Analysis;
using Embarance.Enums;

namespace Embarance.Findings.Rules;

/// <summary>
/// The claim's documents give more than one damage amount in the same currency (an estimate and an invoice that differ).
/// Low: a revised estimate is normal; the reviewer decides which one counts.
/// </summary>
public class MultipleAmountsRule : IClaimRule
{
    private const string DefaultCurrency = "TRY";
    private static readonly string[] AmountKeys = [FieldKeys.EstimatedRepairCost, FieldKeys.InvoiceAmount];

    public IEnumerable<FindingDraft> Evaluate(ClaimAnalysisInput input)
    {
        var fields = input.ValidFields.ToList();
        return fields
            .Where(x => AmountKeys.Contains(x.Field.Key))
            .Select(x => (Currency: CurrencyOf(fields, x.State), Observation: Observation.FromField(x.State, x.Field)))
            .GroupBy(x => x.Currency)
            .Select(g => Observations.Difference(g.Select(x => x.Observation).ToList(), ClaimRuleCodes.MultipleAmounts,
                null, FindingSeverity.Low, subjectPrefix: $"{g.Key}:"))
            .Where(f => f is not null)
            .Select(f => f!);
    }

    private static string CurrencyOf(IEnumerable<(DocumentState State, ExtractedField Field)> fields, DocumentState state)
        => fields.FirstOrDefault(x => x.State == state && x.Field.Key == FieldKeys.Currency).Field?.NormalizedValue ?? DefaultCurrency;
}
