using System;
using System.Linq;
using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Enums;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Embarance.Findings;

public class ClaimFindingTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc);

    private static FindingDraft Draft(string subject = "34ABC123|34ABD123", double confidence = 0.95)
        => new(FindingKind.Inconsistency, ClaimRuleCodes.ValueMismatch, FindingSeverity.High, confidence, FieldKeys.PlateNumber, null,
            subject, [new FindingEvidence(null, null, null, null, null, "34ABC123", null)]);

    [Fact]
    public void Analyzing_again_keeps_a_decision_retires_what_is_gone_and_adds_what_is_new()
    {
        var reconciler = new ClaimFindingReconciler();
        var claimId = Guid.NewGuid();
        var first = reconciler.Reconcile(Guid.NewGuid(), claimId, [], [Draft("a"), Draft("b")], Guid.NewGuid, Now);
        var kept = first.Single(f => f.Subject == "a");
        kept.Review(FindingReviewStatus.Dismissed, "Plaka değişikliği belgeli", Guid.NewGuid(), Now);

        var second = reconciler.Reconcile(Guid.NewGuid(), claimId, first.ToList(), [Draft("a", confidence: 0.8), Draft("c")], Guid.NewGuid, Now);

        second.Count.ShouldBe(3);
        (kept.ReviewStatus, kept.IsActive, kept.Confidence).ShouldBe((FindingReviewStatus.Dismissed, true, 0.8));
        second.Single(f => f.Subject == "b").IsActive.ShouldBeFalse();
        second.Single(f => f.Subject == "c").ReviewStatus.ShouldBe(FindingReviewStatus.Open);
    }

    [Fact]
    public void A_very_long_difference_keeps_one_stored_finding()
    {
        var reconciler = new ClaimFindingReconciler();
        var claimId = Guid.NewGuid();
        var draft = Draft(new string('A', 3000));
        draft.Fingerprint.Length.ShouldBeLessThanOrEqualTo(FindingConstants.FingerprintMaxLength);

        var first = reconciler.Reconcile(Guid.NewGuid(), claimId, [], [draft], Guid.NewGuid, Now);
        reconciler.Reconcile(Guid.NewGuid(), claimId, first, [Draft(new string('A', 3000))], Guid.NewGuid, Now).Count.ShouldBe(1);
    }

    [Fact]
    public void A_dismissal_needs_a_reason_and_a_retired_finding_cannot_be_reviewed()
    {
        var finding = new ClaimFindingReconciler().Reconcile(Guid.NewGuid(), Guid.NewGuid(), [], [Draft()], Guid.NewGuid, Now).Single();

        Should.Throw<BusinessException>(() => finding.Review(FindingReviewStatus.Dismissed, " ", Guid.NewGuid(), Now))
            .Code.ShouldBe(ExceptionCodes.Finding.ReasonRequired);

        var reviewer = Guid.NewGuid();
        finding.Review(FindingReviewStatus.Confirmed, null, reviewer, Now);
        (finding.ReviewStatus, finding.ReviewedByUserId, finding.ReviewedAt).ShouldBe((FindingReviewStatus.Confirmed, reviewer, Now));

        finding.Retire();
        Should.Throw<BusinessException>(() => finding.Review(FindingReviewStatus.Open, null, reviewer, Now))
            .Code.ShouldBe(ExceptionCodes.Finding.NotActive);
    }

    [Fact]
    public void Every_review_decision_is_kept_so_reopening_does_not_lose_the_dismissal_reason()
    {
        var finding = new ClaimFindingReconciler().Reconcile(Guid.NewGuid(), Guid.NewGuid(), [], [Draft()], Guid.NewGuid, Now).Single();
        var reviewer = Guid.NewGuid();

        finding.Review(FindingReviewStatus.Dismissed, "Plaka değişikliği belgeli", reviewer, Now);
        finding.Review(FindingReviewStatus.Open, null, reviewer, Now.AddMinutes(1));

        (finding.ReviewStatus, finding.ReviewNote).ShouldBe((FindingReviewStatus.Open, null));
        finding.ReviewHistory.Select(r => (r.Status, r.Note, r.UserId, r.At)).ShouldBe([
            (FindingReviewStatus.Dismissed, "Plaka değişikliği belgeli", reviewer, Now),
            (FindingReviewStatus.Open, null, reviewer, Now.AddMinutes(1))
        ]);
    }

    [Fact]
    public void Requirements_only_name_fields_their_document_has()
    {
        var set = ClaimRequirementSet.CreateDefault(Guid.NewGuid(), Guid.NewGuid());

        Should.Throw<BusinessException>(() => set.Replace([new DocumentRequirement(DocumentCategory.Invoice, [FieldKeys.PlateNumber, FieldKeys.ChassisNumber])]))
            .Code.ShouldBe(ExceptionCodes.Finding.InvalidRequirement);
        Should.Throw<BusinessException>(() => set.Replace([new DocumentRequirement(DocumentCategory.Invoice, []), new DocumentRequirement(DocumentCategory.Invoice, [])]))
            .Code.ShouldBe(ExceptionCodes.Finding.InvalidRequirement);

        set.Replace([new DocumentRequirement(DocumentCategory.Invoice, [FieldKeys.InvoiceAmount])]);
        set.Documents.Single().RequiredFields.ShouldBe([FieldKeys.InvoiceAmount]);
    }
}
