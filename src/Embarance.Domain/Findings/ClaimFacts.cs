using System.Collections.Generic;
using System.Linq;
using Embarance.Analysis;
using Embarance.Enums;

namespace Embarance.Findings;

/// <summary>A value the claim's documents agree on, with every place that states it. The summary may only use these.</summary>
public sealed record ClaimFact(string Id, string Key, string Value, string NormalizedValue, IReadOnlyList<FindingEvidence> Evidence);

public static class ClaimFacts
{
    /// <summary>What an incident summary is made of. Names and identity numbers are left out: personal data.</summary>
    public static readonly IReadOnlyList<string> Keys =
    [
        FieldKeys.IncidentDate, FieldKeys.IncidentTime, FieldKeys.IncidentLocation, FieldKeys.IncidentDescription,
        FieldKeys.PlateNumber, FieldKeys.Make, FieldKeys.Model, FieldKeys.ModelYear, FieldKeys.ChassisNumber,
        FieldKeys.PolicyNumber, FieldKeys.ReportNumber, FieldKeys.EstimatedRepairCost, FieldKeys.InvoiceAmount, FieldKeys.Currency
    ];

    /// <summary>Reliable values (valid, grounded, confident) that no other document contradicts.</summary>
    public static List<ClaimFact> From(ClaimAnalysisInput input)
    {
        var fields = input.ValidFields.Where(x => !x.Field.NeedsReview && !x.Field.IsSensitive).ToList();
        var facts = new List<ClaimFact>();
        foreach (var key in Keys)
        {
            var stated = fields.Where(x => x.Field.Key == key).ToList();
            if (stated.Count == 0 || stated.Select(x => x.Field.NormalizedValue).Distinct().Count() > 1)
            {
                continue;
            }

            var best = stated.MaxBy(x => x.Field.Confidence).Field;
            facts.Add(new ClaimFact($"f{facts.Count + 1}", key, best.Value!, best.NormalizedValue!,
                stated.Select(x => new FindingEvidence(x.State.Document.Id, x.State.Document.CurrentVersion!.Id, x.Field.ExtractedFieldId,
                    x.Field.PageNumber, x.Field.SourceText, x.Field.Value, x.State.Document.Category)).ToList()));
        }

        return facts;
    }
}
