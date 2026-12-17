using System;
using System.Linq;
using Embarance.Constants;
using Embarance.Enums;
using Embarance.Findings;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Embarance.Analysis;

public class FieldDecisionTests
{
    private static (ClaimScenario Scenario, Documents.ClaimDocument Document) Report(params (string Key, string Value, string Source)[] fields)
    {
        var scenario = new ClaimScenario();
        return (scenario, scenario.Add(DocumentCategory.AccidentReport, fields));
    }

    private static ReviewedField Field(ClaimScenario scenario, Documents.ClaimDocument document, string key)
        => scenario.StateOf(document).Fields.Single(f => f.Key == key);

    [Fact]
    public void A_correction_is_checked_and_used_while_the_models_value_is_kept()
    {
        var (scenario, document) = Report((FieldKeys.PlateNumber, "34 ABC 123", "Plaka: 34 ABC 123"));
        var original = scenario.StateOf(document).Analysis!.Fields.Single();

        var decision = scenario.Decide(document, new FieldDecisionRequest(FieldKeys.PlateNumber, FieldDecisionKind.Corrected, "34 abc 124", null));

        decision.NormalizedValue.ShouldBe("34ABC124");
        decision.ExtractedFieldId.ShouldBe(original.Id);
        decision.DocumentVersionId.ShouldBe(document.CurrentVersion!.Id);
        original.Value.ShouldBe("34 ABC 123");
        var field = Field(scenario, document, FieldKeys.PlateNumber);
        (field.Value, field.NormalizedValue, field.Confidence, field.NeedsReview).ShouldBe(("34 abc 124", "34ABC124", 1d, false));
        field.PageNumber.ShouldBe(1);
    }

    [Fact]
    public void An_invalid_correction_is_refused()
    {
        var (scenario, document) = Report((FieldKeys.PlateNumber, "34 ABC 123", "Plaka: 34 ABC 123"));

        Should.Throw<BusinessException>(() => scenario.Decide(document,
                new FieldDecisionRequest(FieldKeys.PlateNumber, FieldDecisionKind.Corrected, "ABC", null)))
            .Code.ShouldBe(ExceptionCodes.FieldReview.InvalidValue);
    }

    [Fact]
    public void Confirming_needs_a_valid_value_and_ends_the_fields_review()
    {
        var (scenario, document) = Report(
            (FieldKeys.PlateNumber, "XYZ", "Plaka: XYZ"),
            (FieldKeys.IncidentDate, "14.11.2026", "Tarih 14.11.2026"));
        Field(scenario, document, FieldKeys.PlateNumber).NeedsReview.ShouldBeTrue();

        Should.Throw<BusinessException>(() => scenario.Decide(document,
                new FieldDecisionRequest(FieldKeys.PlateNumber, FieldDecisionKind.Confirmed, null, null)))
            .Code.ShouldBe(ExceptionCodes.FieldReview.NothingToConfirm);

        var decision = scenario.Decide(document, new FieldDecisionRequest(FieldKeys.IncidentDate, FieldDecisionKind.Confirmed, "ignored", null));
        decision.NormalizedValue.ShouldBe("2026-11-14");
        Field(scenario, document, FieldKeys.IncidentDate).Confidence.ShouldBe(1);
    }

    [Fact]
    public void A_rejection_needs_a_reason_and_takes_the_value_away()
    {
        var (scenario, document) = Report((FieldKeys.PlateNumber, "34 ABC 123", "Plaka: 34 ABC 123"));

        Should.Throw<BusinessException>(() => scenario.Decide(document,
                new FieldDecisionRequest(FieldKeys.PlateNumber, FieldDecisionKind.Rejected, null, "  ")))
            .Code.ShouldBe(ExceptionCodes.FieldReview.ReasonRequired);

        scenario.Decide(document, new FieldDecisionRequest(FieldKeys.PlateNumber, FieldDecisionKind.Rejected, null, "Yanlış satır okunmuş"));
        scenario.StateOf(document).Fields.ShouldBeEmpty();
        ReviewedFields.Of(scenario.StateOf(document).Analysis, scenario.StateOf(document).Decisions)
            .Single().IsRejected.ShouldBeTrue();
    }

    [Fact]
    public void A_value_the_model_missed_can_be_added_when_the_category_has_that_field()
    {
        var (scenario, document) = Report((FieldKeys.PlateNumber, "34 ABC 123", "Plaka: 34 ABC 123"));

        scenario.Decide(document, new FieldDecisionRequest(FieldKeys.IncidentDate, FieldDecisionKind.Corrected, "14/11/2026", "Sayfa 2'de"));

        var added = Field(scenario, document, FieldKeys.IncidentDate);
        (added.NormalizedValue, added.ExtractedFieldId, added.PageNumber).ShouldBe(("2026-11-14", (Guid?)null, (int?)null));
        Should.Throw<BusinessException>(() => scenario.Decide(document,
                new FieldDecisionRequest(FieldKeys.InvoiceAmount, FieldDecisionKind.Corrected, "100", null)))
            .Code.ShouldBe(ExceptionCodes.FieldReview.UnknownField);
        Should.Throw<BusinessException>(() => scenario.Decide(document,
                new FieldDecisionRequest(FieldKeys.IncidentTime, FieldDecisionKind.Confirmed, null, null)))
            .Code.ShouldBe(ExceptionCodes.FieldReview.NothingToConfirm);
    }

    [Fact]
    public void The_latest_decision_counts_and_a_confirmation_keeps_the_corrected_value()
    {
        var (scenario, document) = Report((FieldKeys.PlateNumber, "34 ABC 123", "Plaka: 34 ABC 123"));
        var at = DateTime.UtcNow;

        scenario.Decide(document, new FieldDecisionRequest(FieldKeys.PlateNumber, FieldDecisionKind.Rejected, null, "Silik"), at);
        scenario.Decide(document, new FieldDecisionRequest(FieldKeys.PlateNumber, FieldDecisionKind.Corrected, "06 XY 99", null), at.AddSeconds(1));
        var confirmed = scenario.Decide(document, new FieldDecisionRequest(FieldKeys.PlateNumber, FieldDecisionKind.Confirmed, null, null), at.AddSeconds(2));

        confirmed.NormalizedValue.ShouldBe("06XY99");
        Field(scenario, document, FieldKeys.PlateNumber).Decision.ShouldBe(confirmed);
        scenario.StateOf(document).Decisions.Count.ShouldBe(3);
    }

    [Fact]
    public void A_rejected_document_takes_no_decisions()
    {
        var (scenario, document) = Report((FieldKeys.PlateNumber, "34 ABC 123", "Plaka: 34 ABC 123"));
        document.Reject("Başka dosyanın belgesi", null, DateTime.UtcNow);

        Should.Throw<BusinessException>(() => scenario.Decide(document,
                new FieldDecisionRequest(FieldKeys.PlateNumber, FieldDecisionKind.Confirmed, null, null)))
            .Code.ShouldBe(ExceptionCodes.Document.NotEditable);
    }

    [Fact]
    public void A_corrected_value_is_what_the_claim_rules_compare()
    {
        var scenario = new ClaimScenario(new Claims.ClaimDetails(PlateNumber: "34ABC123"));
        var report = scenario.Add(DocumentCategory.AccidentReport, (FieldKeys.PlateNumber, "34 ABC 128", "Plaka: 34 ABC 128"));
        Mismatches(scenario).ShouldBe(1);

        scenario.Decide(report, new FieldDecisionRequest(FieldKeys.PlateNumber, FieldDecisionKind.Corrected, "34 ABC 123", "OCR 3'ü 8 okumuş"));

        Mismatches(scenario).ShouldBe(0);
    }

    [Fact]
    public void A_value_added_by_a_person_fills_a_missing_required_field()
    {
        var scenario = new ClaimScenario();
        var report = scenario.Add(DocumentCategory.AccidentReport, (FieldKeys.IncidentLocation, "Kadıköy", "Yer: Kadıköy"));
        MissingFields(scenario).ShouldContain(FieldKeys.IncidentDate);

        scenario.Decide(report, new FieldDecisionRequest(FieldKeys.IncidentDate, FieldDecisionKind.Corrected, "14.11.2026", null));

        MissingFields(scenario).ShouldNotContain(FieldKeys.IncidentDate);
    }

    [Fact]
    public void A_review_is_completed_only_when_every_doubtful_field_has_a_decision()
    {
        var (scenario, document) = Report(
            (FieldKeys.PlateNumber, "XYZ", "Plaka: XYZ"),
            (FieldKeys.IncidentLocation, "Moda", "Yer"),
            (FieldKeys.IncidentDate, "14.11.2026", "Tarih 14.11.2026"));
        document.Status.ShouldBe(DocumentStatus.NeedsReview);
        var userId = Guid.NewGuid();

        var refused = Should.Throw<BusinessException>(() => Complete(scenario, document, userId));
        refused.Code.ShouldBe(ExceptionCodes.Document.ReviewIncomplete);
        refused.Data["fields"].ShouldBe($"{FieldKeys.PlateNumber}, {FieldKeys.IncidentLocation}");

        scenario.Decide(document, new FieldDecisionRequest(FieldKeys.PlateNumber, FieldDecisionKind.Corrected, "34 ABC 123", null));
        scenario.Decide(document, new FieldDecisionRequest(FieldKeys.IncidentLocation, FieldDecisionKind.Rejected, null, "Yer yazmıyor"));
        var now = DateTime.UtcNow;
        Complete(scenario, document, userId, now);

        document.Status.ShouldBe(DocumentStatus.Processed);
        (document.ReviewCompletedByUserId, document.ReviewCompletedAt).ShouldBe((userId, now));
        Should.Throw<BusinessException>(() => Complete(scenario, document, userId)).Code.ShouldBe(ExceptionCodes.Document.NotInReview);
    }

    [Fact]
    public void An_uncertain_category_must_be_confirmed_before_the_review_is_completed()
    {
        var scenario = new ClaimScenario();
        var document = scenario.AddUnclassified();
        scenario.StateOf(document).Analysis!.CategoryNeedsReview.ShouldBeTrue();

        Should.Throw<BusinessException>(() => Complete(scenario, document, null)).Data["fields"].ShouldBe("category");

        document.ChangeCategory(DocumentCategory.Invoice);
        Complete(scenario, document, null);
        document.Status.ShouldBe(DocumentStatus.Processed);
    }

    private static void Complete(ClaimScenario scenario, Documents.ClaimDocument document, Guid? userId, DateTime? now = null)
    {
        var state = scenario.StateOf(document);
        document.CompleteReview(state.Analysis, state.Decisions, userId, now ?? DateTime.UtcNow);
    }

    private static int Mismatches(ClaimScenario scenario)
        => ClaimRules.All.SelectMany(r => r.Evaluate(scenario.Input)).Count(f => f.RuleCode == ClaimRuleCodes.ValueMismatch);

    private static string?[] MissingFields(ClaimScenario scenario)
        => ClaimRules.All.SelectMany(r => r.Evaluate(scenario.Input))
            .Where(f => f.Kind == FindingKind.MissingField && f.Category == DocumentCategory.AccidentReport)
            .Select(f => f.FieldKey).ToArray();
}
