using System;
using System.Linq;
using Embarance.Analysis;
using Embarance.Claims;
using Embarance.Enums;
using Shouldly;
using Xunit;

namespace Embarance.Findings;

public class ClaimNarrativeTests
{
    private static ClaimScenario Scenario()
    {
        var scenario = new ClaimScenario();
        scenario.Add(DocumentCategory.AccidentReport,
            (FieldKeys.IncidentDate, "14.11.2026", "Kaza Tarihi: 14.11.2026"),
            (FieldKeys.IncidentLocation, "Kadıköy Moda Caddesi", "Yer: Kadıköy Moda Caddesi"),
            (FieldKeys.PlateNumber, "34 ABC 123", "Plaka: 34 ABC 123"),
            (FieldKeys.NationalIdNumber, "10000000146", "TC 10000000146"));
        scenario.Add(DocumentCategory.PolicyDocument, (FieldKeys.PlateNumber, "34ABC123", "Plaka 34ABC123"));
        return scenario;
    }

    [Fact]
    public void Facts_are_the_agreed_reliable_values_with_every_source_and_never_sensitive_ones()
    {
        var facts = ClaimFacts.From(Scenario().Input);

        facts.Select(f => f.Key).ShouldBe([FieldKeys.IncidentDate, FieldKeys.IncidentLocation, FieldKeys.PlateNumber], ignoreOrder: true);
        facts.Select(f => f.Id).ShouldBe(["f1", "f2", "f3"]);
        facts.Single(f => f.Key == FieldKeys.PlateNumber).Evidence.Count.ShouldBe(2);
    }

    [Fact]
    public void Values_that_differ_are_no_fact()
    {
        var scenario = Scenario();
        scenario.Add(DocumentCategory.ExpertReport, (FieldKeys.PlateNumber, "34 ABD 123", "Plaka 34 ABD 123"));

        ClaimFacts.From(scenario.Input).ShouldNotContain(f => f.Key == FieldKeys.PlateNumber);
    }

    [Theory]
    [InlineData("Kaza 14 Kasım 2026 tarihinde Kadıköy Moda Caddesi'nde oldu.", true)]
    [InlineData("Kaza 15.11.2026 tarihinde oldu.", false)]          // a number no cited fact has
    [InlineData("Sürücü kusurludur ve hasar ödenmelidir.", false)]   // a decision
    [InlineData("Kaza 14.11.2026 tarihinde oldu.", true)]
    [InlineData("F1: 14.11.2026, F2: Kadıköy Moda Caddesi.", false)] // fact ids are no summary
    [InlineData("Kaza 14.11.2026 tarihinde Ankara'da oldu.", false)]  // a place no cited fact names
    [InlineData("Dolandırıcılık şüphesi bulunan kaza 14.11.2026 tarihinde oldu.", false)]
    [InlineData("Sigorta şirketi 14.11.2026 tarihli talebi reddetti.", false)]
    public void A_sentence_stands_only_on_its_cited_facts_and_decides_nothing(string text, bool kept)
    {
        var facts = ClaimFacts.From(Scenario().Input);

        var sentences = ClaimNarrative.Validate([new SummarySentence(text, ["f1", "f2"])], facts);

        sentences.Count.ShouldBe(kept ? 1 : 0);
    }

    [Fact]
    public void A_number_must_be_a_whole_number_of_a_cited_fact()
    {
        var facts = ClaimFacts.From(Scenario().Input);

        ClaimNarrative.Validate([new SummarySentence("Araç 3 kez takla attı.", ["f3"])], facts).ShouldBeEmpty();
        ClaimNarrative.Validate([new SummarySentence("Olaydaki aracın plakası 34 ABC 123'tür.", ["f3"])], facts).Count.ShouldBe(1);
    }

    [Fact]
    public void Unknown_citations_are_dropped_and_a_sentence_without_one_is_not_kept()
    {
        var facts = ClaimFacts.From(Scenario().Input);

        ClaimNarrative.Validate([new SummarySentence("Kaza 14.11.2026 tarihinde oldu.", ["f1", "f9"])], facts)
            .Single().FactIds.ShouldBe(["f1"]);
        ClaimNarrative.Validate([new SummarySentence("Kaza bir kavşakta oldu.", ["f9"])], facts).ShouldBeEmpty();
    }

    [Fact]
    public void Without_a_model_the_narrative_states_the_facts_and_what_could_not_be_verified()
    {
        var facts = ClaimFacts.From(new ClaimScenario().Input);
        var sentences = ClaimNarrative.Fallback(facts);

        sentences.ShouldAllBe(s => s.FactIds.Count == 0);
        sentences.Select(s => s.Text).ShouldContain(t => t.Contains(ClaimNarrative.NotVerified));

        var known = ClaimNarrative.Fallback(ClaimFacts.From(Scenario().Input));
        known.ShouldContain(s => s.Text.Contains("14.11.2026") && s.FactIds.SequenceEqual(new[] { "f1" }));
    }

    [Fact]
    public void A_stored_sentence_carries_the_sources_of_its_facts()
    {
        var facts = ClaimFacts.From(Scenario().Input);

        var statements = ClaimNarrative.ToStatements([new SummarySentence("Plaka 34 ABC 123.", ["f3"]), new SummarySentence("Yer doğrulanamadı.", [])], facts);

        statements[0].Sources.Select(s => s.SourceText).ShouldBe(["Plaka: 34 ABC 123", "Plaka 34ABC123"], ignoreOrder: true);
        statements[1].Sources.ShouldBeEmpty();
    }
}
