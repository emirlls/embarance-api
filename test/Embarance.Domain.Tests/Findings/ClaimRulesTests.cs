using System;
using System.Collections.Generic;
using System.Linq;
using Embarance.Analysis;
using Embarance.Claims;
using Embarance.Enums;
using Shouldly;
using Xunit;

namespace Embarance.Findings;

public class ClaimRulesTests
{
    private static List<FindingDraft> Evaluate(ClaimScenario scenario)
        => ClaimRules.All.SelectMany(rule => rule.Evaluate(scenario.Input)).ToList();

    /// <summary>All required documents with all required fields, consistent: no findings.</summary>
    private static ClaimScenario Complete(ClaimDetails? details = null)
    {
        var scenario = new ClaimScenario(details);
        scenario.Add(DocumentCategory.AccidentReport,
            (FieldKeys.IncidentDate, "14.11.2026", "Kaza Tarihi: 14.11.2026"),
            (FieldKeys.IncidentLocation, "Kadıköy Moda Caddesi", "Yer: Kadıköy Moda Caddesi"),
            (FieldKeys.PlateNumber, "34 ABC 123", "Plaka: 34 ABC 123"));
        scenario.Add(DocumentCategory.VehicleRegistration,
            (FieldKeys.PlateNumber, "34ABC123", "Plaka 34ABC123"),
            (FieldKeys.ChassisNumber, "WVWZZZ1JZXW000001", "Şasi WVWZZZ1JZXW000001"),
            (FieldKeys.FullName, "ALİ VELİ", "Sahibi ALİ VELİ"));
        scenario.Add(DocumentCategory.DriverLicense, (FieldKeys.FullName, "MEHMET KAYA", "Adı MEHMET KAYA"));
        scenario.Add(DocumentCategory.PolicyDocument,
            (FieldKeys.PolicyNumber, "KSK-2026/00123", "Poliçe No: KSK-2026/00123"),
            (FieldKeys.PlateNumber, "34 ABC 123", "Plaka 34 ABC 123"),
            (FieldKeys.FullName, "Ali Veli", "Sigortalı Ali Veli"));
        return scenario;
    }

    [Fact]
    public void A_complete_consistent_claim_has_no_findings()
    {
        Evaluate(Complete(new ClaimDetails(PlateNumber: "34abc123", PolicyNumber: "ksk-2026/00123",
            IncidentDate: new DateTime(2026, 11, 14), InsuredName: "ALI VELI"))).ShouldBeEmpty();
    }

    [Fact]
    public void A_missing_required_document_is_found_with_less_confidence_while_documents_are_unclassified()
    {
        var scenario = new ClaimScenario();
        scenario.Add(DocumentCategory.AccidentReport);

        var missing = Evaluate(scenario).Where(f => f.Kind == FindingKind.MissingDocument).ToList();
        missing.Select(f => f.Category).ShouldBe(
            [DocumentCategory.VehicleRegistration, DocumentCategory.DriverLicense, DocumentCategory.PolicyDocument], ignoreOrder: true);
        missing.ShouldAllBe(f => f.Severity == FindingSeverity.High && f.Confidence == 1);

        scenario.AddUnanalyzed();
        Evaluate(scenario).Where(f => f.Kind == FindingKind.MissingDocument).ShouldAllBe(f => f.Confidence < 1);
    }

    [Fact]
    public void A_rejected_document_does_not_count()
    {
        var scenario = Complete();
        var policy = scenario.Input.Documents.Single(d => d.Document.Category == DocumentCategory.PolicyDocument).Document;
        policy.Reject("Okunaksız", null, DateTime.UtcNow);

        Evaluate(scenario).ShouldContain(f => f.Kind == FindingKind.MissingDocument && f.Category == DocumentCategory.PolicyDocument);
    }

    [Fact]
    public void A_required_field_without_a_valid_value_is_missing_but_not_before_the_document_is_analyzed()
    {
        var scenario = Complete();
        scenario.Add(DocumentCategory.AccidentReport, (FieldKeys.IncidentDate, "31.02.2026", "Tarih 31.02.2026"));
        scenario.Input.Documents.First(d => d.Document.Category == DocumentCategory.AccidentReport).Document.Reject("ikinci kopya", null, DateTime.UtcNow);

        var missing = Evaluate(scenario).Where(f => f.Kind == FindingKind.MissingField).ToList();
        missing.Select(f => f.FieldKey).ShouldBe([FieldKeys.IncidentDate, FieldKeys.IncidentLocation, FieldKeys.PlateNumber], ignoreOrder: true);
        missing.ShouldAllBe(f => f.Category == DocumentCategory.AccidentReport && f.Severity == FindingSeverity.Medium);

        var waiting = new ClaimScenario();
        waiting.AddUnanalyzed(DocumentCategory.AccidentReport);
        Evaluate(waiting).ShouldNotContain(f => f.Kind == FindingKind.MissingField);
    }

    [Fact]
    public void A_failed_or_unreadable_document_is_found()
    {
        var scenario = Complete();
        var failed = scenario.AddUnanalyzed(DocumentCategory.ExpertReport);
        failed.MarkProcessingFailed(failed.CurrentVersion!.Id);
        var blurred = scenario.AddWithAnalysis(DocumentCategory.Invoice, "F4TUR4", ocrConfidence: 0.3);

        var unreadable = Evaluate(scenario).Where(f => f.Kind == FindingKind.UnreadableDocument).ToList();
        unreadable.Select(f => f.Evidence.Single().ClaimDocumentId).ShouldBe([failed.Id, blurred.Id], ignoreOrder: true);
    }

    [Fact]
    public void An_owner_name_read_without_turkish_letters_is_the_same_person()
    {
        var scenario = new ClaimScenario(new ClaimDetails { InsuredName = "Ali Şahin Çelik" });
        scenario.Add(DocumentCategory.VehicleRegistration, (FieldKeys.FullName, "ALI SAHIN CELIK", "Sahibi ALI SAHIN CELIK"));
        scenario.Add(DocumentCategory.PolicyDocument, (FieldKeys.FullName, "ALİ ŞAHİN ÇELİK", "Sigortalı ALİ ŞAHİN ÇELİK"));

        Evaluate(scenario).ShouldNotContain(f => f.RuleCode == ClaimRuleCodes.OwnerMismatch);
    }

    [Fact]
    public void A_required_document_that_could_not_be_read_is_one_finding_not_one_per_missing_field()
    {
        var scenario = new ClaimScenario();
        var failed = scenario.AddUnanalyzed(DocumentCategory.AccidentReport);
        failed.MarkProcessingFailed(failed.CurrentVersion!.Id);
        scenario.AddWithAnalysis(DocumentCategory.VehicleRegistration, "R", ocrConfidence: 0.2);

        var findings = Evaluate(scenario);
        findings.Count(f => f.Kind == FindingKind.UnreadableDocument).ShouldBe(2);
        findings.Where(f => f.Kind == FindingKind.MissingField).ShouldBeEmpty();
    }

    [Fact]
    public void A_damage_photo_without_text_is_no_unreadable_document()
    {
        var scenario = Complete();
        scenario.AddWithAnalysis(DocumentCategory.DamagePhoto, "", ocrConfidence: 0);

        Evaluate(scenario).ShouldBeEmpty();
    }

    [Fact]
    public void A_policy_number_written_with_other_separators_and_a_local_midnight_date_are_the_same()
    {
        Evaluate(Complete(new ClaimDetails(PolicyNumber: "KSK 2026 00123",
            IncidentDate: new DateTime(2026, 11, 13, 21, 0, 0, DateTimeKind.Utc)))).ShouldBeEmpty();
    }

    [Fact]
    public void Different_plates_are_a_high_severity_difference_with_their_sources()
    {
        var scenario = Complete(new ClaimDetails(PlateNumber: "34 ABC 123"));
        scenario.Add(DocumentCategory.ExpertReport, (FieldKeys.PlateNumber, "34 ABD 123", "Araç: 34 ABD 123"));

        var finding = Evaluate(scenario).Single();
        (finding.Kind, finding.RuleCode, finding.FieldKey, finding.Severity)
            .ShouldBe((FindingKind.Inconsistency, ClaimRuleCodes.ValueMismatch, FieldKeys.PlateNumber, FindingSeverity.High));
        finding.Evidence.Select(e => e.Value).Distinct().ShouldBe(["34ABC123", "34ABD123"], ignoreOrder: true);
        var source = finding.Evidence.Single(e => e.Value == "34ABD123");
        (source.PageNumber, source.SourceText).ShouldBe((1, "Araç: 34 ABD 123"));
        finding.Evidence.ShouldContain(e => e.ClaimDocumentId == null && e.Value == "34ABC123"); // the claim record
        finding.Confidence.ShouldBe(0.95);
    }

    [Fact]
    public void A_date_on_the_claim_record_that_differs_from_the_documents_is_a_medium_difference()
    {
        var finding = Evaluate(Complete(new ClaimDetails(IncidentDate: new DateTime(2026, 11, 13)))).Single();

        (finding.FieldKey, finding.Severity).ShouldBe((FieldKeys.IncidentDate, FindingSeverity.Medium));
        finding.Evidence.Select(e => e.Value).Distinct().ShouldBe(["2026-11-13", "2026-11-14"], ignoreOrder: true);
    }

    [Fact]
    public void An_owner_other_than_the_insured_is_a_low_difference()
    {
        var finding = Evaluate(Complete(new ClaimDetails(InsuredName: "Ayşe Kaya"))).Single();

        (finding.RuleCode, finding.Severity).ShouldBe((ClaimRuleCodes.OwnerMismatch, FindingSeverity.Low));
    }

    [Fact]
    public void Different_damage_amounts_are_a_low_difference()
    {
        var scenario = Complete();
        scenario.Add(DocumentCategory.ExpertReport, (FieldKeys.EstimatedRepairCost, "12.450,75", "Toplam hasar 12.450,75 TL"));
        scenario.Add(DocumentCategory.Invoice, (FieldKeys.InvoiceAmount, "12.000,00", "Genel Toplam: 12.000,00 TL"));

        var finding = Evaluate(scenario).Single();
        (finding.RuleCode, finding.Severity).ShouldBe((ClaimRuleCodes.MultipleAmounts, FindingSeverity.Low));
    }

    [Fact]
    public void The_same_difference_has_the_same_fingerprint_whatever_the_order()
    {
        FindingDraft Plate(string first, string second)
        {
            var scenario = Complete();
            scenario.Add(DocumentCategory.ExpertReport, (FieldKeys.PlateNumber, first, $"Plaka {first}"));
            scenario.Add(DocumentCategory.Invoice, (FieldKeys.PlateNumber, second, $"Plaka {second}"));
            return Evaluate(scenario).Single();
        }

        Plate("06 XY 1234", "34 ABC 123").Fingerprint.ShouldBe(Plate("34 ABC 123", "06 XY 1234").Fingerprint);
    }
}
