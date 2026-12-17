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

    /// <summary>
    /// Word beginnings of a decision, a judgement or an accusation; a summary describes, people decide. Folded like the
    /// text (ı → i), so they match whatever the casing.
    /// </summary>
    private static readonly string[] DecisionWords = new[]
    {
        "kusur", "hatalı", "ödeme", "ödenm", "ödenec", "ödenir", "öder", "tazmin", "red", "ret", "kabul", "onayla",
        "karşılan", "teminat dışı", "sahte", "dolandır", "suistimal", "hile", "usulsüz", "sorumlu", "şüphe", "suç", "fraud"
    }.Select(TextFold.Fold).ToArray();

    private static readonly (string Key, string Label)[] FallbackFacts =
    [
        (FieldKeys.IncidentDate, "Olay tarihi"),
        (FieldKeys.IncidentLocation, "Olay yeri"),
        (FieldKeys.PlateNumber, "Araç plakası")
    ];

    /// <summary>Capitalized words that are no names: a date written out ("14 Kasım 2026") uses them.</summary>
    private static readonly string[] MonthNames = new[]
    {
        "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"
    }.Select(TextFold.Fold).ToArray();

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
            if (NumbersAreCited(text, sources) && NamesAreCited(text, sources))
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
    {
        var folded = $" {TextFold.Fold(text)} ";
        return DecisionWords.Any(d => folded.Contains($" {d}", StringComparison.Ordinal));
    }

    /// <summary>Every number is a whole number of a cited fact ("3" is not in plate "34 ABC 123").</summary>
    private static bool NumbersAreCited(string text, List<string> sources)
    {
        var numbers = sources.SelectMany(s => Digits.Matches(s).Select(m => m.Value)).ToHashSet();
        return Digits.Matches(text).All(number => numbers.Contains(number.Value));
    }

    /// <summary>
    /// Every name (a capitalized word after the first: a place, a make, plate letters) comes from a cited fact, so the
    /// model cannot move the incident to a city no document names. A Turkish suffix after an apostrophe is ignored.
    /// </summary>
    private static bool NamesAreCited(string text, List<string> sources)
    {
        var words = sources.SelectMany(s => TextFold.Fold(s).Split(' ')).Concat(MonthNames).ToHashSet();
        return text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Skip(1)
            .Select(token => token.Split('\'', '’')[0])
            .Where(token => token.Length > 0 && char.IsUpper(token[0]))
            .All(token => TextFold.Fold(token).Split(' ').All(words.Contains));
    }
}
