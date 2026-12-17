using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Claims;
using Embarance.Constants;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.Identity;

namespace Embarance.Reviews;

/// <summary>Creates tasks and notes on open claims and assigns tasks only to active users of the claim's tenant.</summary>
public class ClaimReviewManager : DomainService
{
    private readonly IIdentityUserRepository _userRepository;

    public ClaimReviewManager(IIdentityUserRepository userRepository)
    {
        _userRepository = userRepository;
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
            var user = await _userRepository.FindAsync(userId.Value, includeDetails: false, cancellationToken);
            if (user is null || !user.IsActive || user.TenantId != task.TenantId)
            {
                throw new BusinessException(ExceptionCodes.ClaimTask.AssigneeNotFound);
            }
        }

        task.Assign(userId);
    }

    public ClaimNote CreateNote(ClaimFile claim, string text)
        => new(GuidGenerator.Create(), claim.TenantId!.Value, claim.Id, text);
}
