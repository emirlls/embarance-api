using System.Collections.Generic;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp;

namespace Embarance.Claims;

/// <summary>
/// The only place that decides which claim status may follow which. Completed and Cancelled are final; every other
/// status may be cancelled.
/// </summary>
public static class ClaimStatusTransitionPolicy
{
    private static readonly IReadOnlyDictionary<ClaimStatus, ClaimStatus[]> WorkflowTransitions =
        new Dictionary<ClaimStatus, ClaimStatus[]>
        {
            [ClaimStatus.Draft] = [ClaimStatus.Submitted],
            [ClaimStatus.Submitted] = [ClaimStatus.DocumentsPending, ClaimStatus.Processing],
            [ClaimStatus.DocumentsPending] = [ClaimStatus.Processing],
            [ClaimStatus.Processing] = [ClaimStatus.ReviewRequired, ClaimStatus.ProcessingFailed],
            [ClaimStatus.ProcessingFailed] = [ClaimStatus.Processing],
            [ClaimStatus.ReviewRequired] = [ClaimStatus.InReview],
            [ClaimStatus.InReview] = [ClaimStatus.WaitingForInformation, ClaimStatus.ReadyForDecision],
            [ClaimStatus.WaitingForInformation] = [ClaimStatus.InReview, ClaimStatus.Processing],
            [ClaimStatus.ReadyForDecision] = [ClaimStatus.Completed, ClaimStatus.InReview]
        };

    public static bool IsClosed(ClaimStatus status) => status is ClaimStatus.Completed or ClaimStatus.Cancelled;

    public static bool CanTransition(ClaimStatus from, ClaimStatus to)
    {
        if (from == to || IsClosed(from))
        {
            return false;
        }

        return to == ClaimStatus.Cancelled
               || (WorkflowTransitions.TryGetValue(from, out var allowed) && System.Array.IndexOf(allowed, to) >= 0);
    }

    public static void EnsureCanTransition(ClaimStatus from, ClaimStatus to)
    {
        if (!CanTransition(from, to))
        {
            throw new BusinessException(ExceptionCodes.Claim.InvalidStatusTransition)
                .WithData(ExceptionDataKeys.From, from.ToString())
                .WithData(ExceptionDataKeys.To, to.ToString());
        }
    }
}
