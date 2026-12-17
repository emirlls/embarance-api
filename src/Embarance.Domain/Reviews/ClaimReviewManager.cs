using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Claims;
using Embarance.Constants;
using Embarance.Identity;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Embarance.Reviews;

/// <summary>Creates tasks and notes on open claims and assigns tasks only to active users of the claim's tenant.</summary>
public class ClaimReviewManager : DomainService
{
    private readonly IOrganizationMembershipRepository _membershipRepository;

    public ClaimReviewManager(IOrganizationMembershipRepository membershipRepository)
    {
        _membershipRepository = membershipRepository;
    }

    public async Task<ClaimTask> CreateTaskAsync(ClaimFile claim, string title, string? description, Guid? assigneeId,
        DateTime? dueAt, CancellationToken cancellationToken = default)
    {
        claim.EnsureOpen();
        var task = new ClaimTask(GuidGenerator.Create(), claim.TenantId!.Value, claim.Id, title, description, dueAt);
        await AssignAsync(task, assigneeId, cancellationToken);
        return task;
    }

    public async Task AssignAsync(ClaimTask task, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (userId.HasValue)
        {
            if (!await _membershipRepository.IsActiveMemberAsync(userId.Value, cancellationToken))
            {
                throw new BusinessException(ExceptionCodes.ClaimTask.AssigneeNotFound);
            }
        }

        task.Assign(userId);
    }

    public ClaimNote CreateNote(ClaimFile claim, string text)
        => new(GuidGenerator.Create(), claim.TenantId!.Value, claim.Id, text);
}
