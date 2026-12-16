using System;
using System.Linq;
using Embarance.Constants;
using Embarance.Enums;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Embarance.Claims;

public class ClaimFileTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc);

    private static ClaimFile NewClaim(ClaimDetails? details = null) =>
        new(Guid.NewGuid(), TenantId, "CLM-2026-000001", details ?? new ClaimDetails(PolicyNumber: "POL-1"),
            ClaimPriority.Normal, slaDueAt: null, createdByUserId: UserId, now: Now);

    private static ClaimFile MoveTo(ClaimFile claim, params ClaimStatus[] path)
    {
        foreach (var status in path)
        {
            claim.ChangeStatus(status, UserId, note: null, Now);
        }

        return claim;
    }

    [Fact]
    public void A_new_claim_starts_as_draft_with_its_first_history_entry()
    {
        var claim = NewClaim();

        claim.Status.ShouldBe(ClaimStatus.Draft);
        var entry = claim.StatusHistory.ShouldHaveSingleItem();
        entry.FromStatus.ShouldBeNull();
        entry.ToStatus.ShouldBe(ClaimStatus.Draft);
        entry.ChangedByUserId.ShouldBe(UserId);
    }

    [Fact]
    public void Changing_status_records_previous_and_new_status_with_user_and_note()
    {
        var claim = NewClaim();

        claim.ChangeStatus(ClaimStatus.Submitted, UserId, "  ready  ", Now.AddMinutes(5));

        claim.Status.ShouldBe(ClaimStatus.Submitted);
        var entry = claim.StatusHistory.Last();
        entry.FromStatus.ShouldBe(ClaimStatus.Draft);
        entry.ToStatus.ShouldBe(ClaimStatus.Submitted);
        entry.ChangedByUserId.ShouldBe(UserId);
        entry.Note.ShouldBe("ready");
        entry.ChangedAt.ShouldBe(Now.AddMinutes(5));
    }

    [Fact]
    public void An_invalid_transition_leaves_status_and_history_unchanged()
    {
        var claim = MoveTo(NewClaim(), ClaimStatus.Cancelled);

        Should.Throw<BusinessException>(() => claim.ChangeStatus(ClaimStatus.InReview, UserId, null, Now))
            .Code.ShouldBe(ExceptionCodes.Claim.InvalidStatusTransition);

        claim.Status.ShouldBe(ClaimStatus.Cancelled);
        claim.StatusHistory.Count.ShouldBe(2);
    }

    [Fact]
    public void A_closed_claim_cannot_be_edited()
    {
        var claim = MoveTo(NewClaim(), ClaimStatus.Cancelled);

        Should.Throw<BusinessException>(() => claim.UpdateDetails(new ClaimDetails(PolicyNumber: "POL-2")))
            .Code.ShouldBe(ExceptionCodes.Claim.Closed);
    }

    [Fact]
    public void A_closed_claim_cannot_be_reassigned()
    {
        var claim = MoveTo(NewClaim(), ClaimStatus.Cancelled);

        Should.Throw<BusinessException>(() => claim.Assign(Guid.NewGuid()))
            .Code.ShouldBe(ExceptionCodes.Claim.Closed);
    }

    [Fact]
    public void Assign_sets_and_clears_the_assignee()
    {
        var claim = NewClaim();
        var adjuster = Guid.NewGuid();

        claim.Assign(adjuster);
        claim.AssignedUserId.ShouldBe(adjuster);

        claim.Assign(null);
        claim.AssignedUserId.ShouldBeNull();
    }

    [Theory]
    [InlineData("34 abc 123", "34ABC123")]
    [InlineData(" 06-ZZ-4567 ", "06ZZ4567")]
    public void Plate_numbers_are_normalised(string input, string expected)
    {
        NewClaim(new ClaimDetails(PlateNumber: input)).PlateNumber.ShouldBe(expected);
    }

    [Fact]
    public void Blank_optional_texts_are_stored_as_null()
    {
        var claim = NewClaim(new ClaimDetails(PolicyNumber: "   ", InsuredName: ""));

        claim.PolicyNumber.ShouldBeNull();
        claim.InsuredName.ShouldBeNull();
    }

    [Fact]
    public void Too_long_texts_are_rejected()
    {
        var tooLong = new string('x', ClaimConstants.PolicyNumberMaxLength + 1);

        Should.Throw<ArgumentException>(() => NewClaim(new ClaimDetails(PolicyNumber: tooLong)));
    }

    [Fact]
    public void Incident_date_is_kept_in_utc()
    {
        var local = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Unspecified);

        NewClaim(new ClaimDetails(IncidentDate: local)).IncidentDate!.Value.Kind.ShouldBe(DateTimeKind.Utc);
    }
}
