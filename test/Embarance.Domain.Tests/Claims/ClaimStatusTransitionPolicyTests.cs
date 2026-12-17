using System;
using System.Linq;
using Embarance.Constants;
using Embarance.Enums;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Embarance.Claims;

public class ClaimStatusTransitionPolicyTests
{
    [Theory]
    [InlineData(ClaimStatus.Draft, ClaimStatus.Submitted)]
    [InlineData(ClaimStatus.Submitted, ClaimStatus.DocumentsPending)]
    [InlineData(ClaimStatus.Submitted, ClaimStatus.Processing)]
    [InlineData(ClaimStatus.DocumentsPending, ClaimStatus.Processing)]
    [InlineData(ClaimStatus.Processing, ClaimStatus.ReviewRequired)]
    [InlineData(ClaimStatus.Processing, ClaimStatus.ProcessingFailed)]
    [InlineData(ClaimStatus.ProcessingFailed, ClaimStatus.Processing)]
    [InlineData(ClaimStatus.ReviewRequired, ClaimStatus.InReview)]
    [InlineData(ClaimStatus.InReview, ClaimStatus.WaitingForInformation)]
    [InlineData(ClaimStatus.InReview, ClaimStatus.ReadyForDecision)]
    [InlineData(ClaimStatus.WaitingForInformation, ClaimStatus.InReview)]
    [InlineData(ClaimStatus.WaitingForInformation, ClaimStatus.Processing)]
    [InlineData(ClaimStatus.ReadyForDecision, ClaimStatus.Completed)]
    [InlineData(ClaimStatus.ReadyForDecision, ClaimStatus.InReview)]
    public void Allows_the_workflow_transitions(ClaimStatus from, ClaimStatus to)
    {
        ClaimStatusTransitionPolicy.CanTransition(from, to).ShouldBeTrue();
    }

    [Theory]
    [InlineData(ClaimStatus.Draft, ClaimStatus.Completed)]
    [InlineData(ClaimStatus.Submitted, ClaimStatus.ReadyForDecision)]
    [InlineData(ClaimStatus.Processing, ClaimStatus.Completed)]
    [InlineData(ClaimStatus.InReview, ClaimStatus.Draft)]
    public void Rejects_skipping_steps(ClaimStatus from, ClaimStatus to)
    {
        ClaimStatusTransitionPolicy.CanTransition(from, to).ShouldBeFalse();
    }

    [Fact]
    public void Every_open_status_can_be_cancelled()
    {
        foreach (var status in Enum.GetValues<ClaimStatus>().Where(s => s is not ClaimStatus.Completed and not ClaimStatus.Cancelled))
        {
            ClaimStatusTransitionPolicy.CanTransition(status, ClaimStatus.Cancelled).ShouldBeTrue(status.ToString());
        }
    }

    [Theory]
    [InlineData(ClaimStatus.Completed)]
    [InlineData(ClaimStatus.Cancelled)]
    public void Closed_statuses_go_nowhere(ClaimStatus closed)
    {
        Enum.GetValues<ClaimStatus>().ShouldAllBe(to => !ClaimStatusTransitionPolicy.CanTransition(closed, to));
    }

    [Fact]
    public void Staying_in_the_same_status_is_not_a_transition()
    {
        ClaimStatusTransitionPolicy.CanTransition(ClaimStatus.InReview, ClaimStatus.InReview).ShouldBeFalse();
    }

    [Fact]
    public void Ensure_throws_a_business_error_naming_both_statuses()
    {
        var exception = Should.Throw<BusinessException>(
            () => ClaimStatusTransitionPolicy.EnsureCanTransition(ClaimStatus.Completed, ClaimStatus.InReview));

        exception.Code.ShouldBe(ExceptionCodes.Claim.InvalidStatusTransition);
        exception.Data[ExceptionDataKeys.From].ShouldBe(nameof(ClaimStatus.Completed));
        exception.Data[ExceptionDataKeys.To].ShouldBe(nameof(ClaimStatus.InReview));
    }
}
