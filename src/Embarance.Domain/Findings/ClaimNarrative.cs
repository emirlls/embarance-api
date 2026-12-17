using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Embarance.Analysis;
using Embarance.Constants;

namespace Embarance.Findings;

/// <summary>
/// Keeps the incident summary honest (spec §4.9): a model's sentence stays only when it cites facts, every number in it
/// comes from those facts, and it decides nothing (fault, payment, acceptance, fraud). Without a usable model answer the
/// summary states the facts as they are and says what the documents do not verify.
/// </summary>
public static class ClaimNarrative
{
    public const string NotVerified = "belgelerde doğrulanamadı";

    /// <summary>Word beginnings of a decision or an accusation; a summary describes, people decide.</summary>
    private static readonly string[] DecisionWords =
    [
        "kusur", "ödeme", "ödenm", "ödenec", "tazminat", "redded", "ret", "kabul", "onayla", "sahte", "dolandır",
        "suistimal", "hile", "usulsüz", "sorumlu", "fraud"
    ];

    private static readonly (string Key, string Label)[] FallbackFacts =
    [
        (FieldKeys.IncidentDate, "Olay tarihi"),
        (FieldKeys.IncidentLocation, "Olay yeri"),
        (FieldKeys.PlateNumber, "Araç plakası")
    ];

    private static readonly Regex Digits = new(@"\d+", RegexOptions.Compiled);

    /// <summary>A fact id (f1, F2) in the text: the model listed facts instead of writing a sentence.</summary>
    private static readonly Regex FactId = new(@"\b[fF]\d+\b", RegexOptions.Compiled);

    public static List<SummarySentence> Validate(IEnumerable<SummarySentence> sentences, IReadOnlyCollection<ClaimFact> facts)
    {
        var byId = facts.ToDictionary(f => f.Id);
        var kept = new List<SummarySentence>();
        foreach (var sentence in sentences)
        {
            var text = string.Join(' ', (sentence.Text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            var cited = (sentence.FactIds ?? []).Where(byId.ContainsKey).Distinct().ToList();
            if (cited.Count == 0 || text.Length == 0 || text.Length > FindingConstants.SummarySentenceMaxLength || Decides(text)
                || FactId.IsMatch(text))
            {
                continue;
            }

            var sources = cited.SelectMany(id => new[] { byId[id].Value, byId[id].NormalizedValue }).ToList();
            if (Digits.Matches(text).All(number => sources.Any(source => source.Contains(number.Value, StringComparison.Ordinal))))
            {
                kept.Add(new SummarySentence(text, cited));
            }

            if (kept.Count == FindingConstants.MaxSummarySentences)
            {
                break;
            }
        }

        return kept;
    }

    public static List<SummarySentence> Fallback(IReadOnlyCollection<ClaimFact> facts)
        => FallbackFacts
            .Select(f => facts.FirstOrDefault(fact => fact.Key == f.Key) is { } fact
                ? new SummarySentence($"{f.Label}: {fact.Value}.", [fact.Id])
                : new SummarySentence($"{f.Label} {NotVerified}.", []))
            .ToList();

    /// <summary>The sentences with their facts' sources, for storing: fact ids only mean something within one analysis.</summary>
    public static List<SummaryStatement> ToStatements(IEnumerable<SummarySentence> sentences, IReadOnlyCollection<ClaimFact> facts)
    {
        var byId = facts.ToDictionary(f => f.Id);
        return sentences
            .Select(s => new SummaryStatement(s.Text,
                s.FactIds.Where(byId.ContainsKey).SelectMany(id => byId[id].Evidence).Distinct().ToList()))
            .ToList();
    }

    private static bool Decides(string text)
        => TextFold.Fold(text).Split(' ').Any(word => DecisionWords.Any(d => word.StartsWith(d, StringComparison.Ordinal)));
}
