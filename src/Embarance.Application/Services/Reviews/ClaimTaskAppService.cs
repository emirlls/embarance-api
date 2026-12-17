using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Access;
using Embarance.Claims;
using Embarance.Constants;
using Embarance.Dtos.Reviews;
using Embarance.Mappings;
using Embarance.Permissions.Claims;
using Embarance.Reviews;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Users;

namespace Embarance.Services.Reviews;

/// <summary>
/// Tasks of the claims a user may see. A task assigned to someone is theirs to see and close even when the claim itself
/// is not assigned to them.
/// </summary>
[Authorize(ClaimPermissions.Default)]
public class ClaimTaskAppService : EmbaranceAppService, IClaimTaskAppService
{
    private readonly ClaimAccessGuard _accessGuard;
    private readonly IClaimTaskRepository _taskRepository;
    private readonly IClaimFileRepository _claimRepository;
    private readonly ClaimReviewManager _reviewManager;

    public ClaimTaskAppService(ClaimAccessGuard accessGuard, IClaimTaskRepository taskRepository,
        IClaimFileRepository claimRepository, ClaimReviewManager reviewManager)
    {
        _accessGuard = accessGuard;
        _taskRepository = taskRepository;
        _claimRepository = claimRepository;
        _reviewManager = reviewManager;
    }

    public async Task<ListResultDto<ClaimTaskDto>> GetListAsync(Guid claimId, CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(claimId, cancellationToken);
        var tasks = await _taskRepository.GetByClaimAsync(claim.Id, cancellationToken);
        return new ListResultDto<ClaimTaskDto>(tasks.Select(t => t.ToDto(claim.ClaimNumber, Clock.Now)).ToList());
    }

    public async Task<PagedResultDto<ClaimTaskDto>> GetMyListAsync(GetMyTasksInput input, CancellationToken cancellationToken = default)
    {
        var (total, tasks) = await _taskRepository.GetAssignedAsync(CurrentUser.GetId(), input.Status, input.SkipCount,
            input.MaxResultCount, cancellationToken);
        var claimIds = tasks.Select(t => t.ClaimFileId).Distinct().ToList();
        var numbers = (await _claimRepository.GetListAsync(c => claimIds.Contains(c.Id), cancellationToken: cancellationToken))
            .ToDictionary(c => c.Id, c => c.ClaimNumber);
        return new PagedResultDto<ClaimTaskDto>(total, tasks.Select(t => t.ToDto(numbers.GetValueOrDefault(t.ClaimFileId, string.Empty), Clock.Now)).ToList());
    }

    [Authorize(ClaimPermissions.ManageTasks)]
    public async Task<ClaimTaskDto> CreateAsync(Guid claimId, CreateClaimTaskDto input, CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(claimId, cancellationToken);
        var task = await _reviewManager.CreateTaskAsync(claim, input.Title, input.Description, input.AssignedUserId, input.DueAt,
            cancellationToken);
        await _taskRepository.InsertAsync(task, autoSave: true, cancellationToken);
        return task.ToDto(claim.ClaimNumber, Clock.Now);
    }

    [Authorize(ClaimPermissions.ManageTasks)]
    public async Task<ClaimTaskDto> UpdateAsync(Guid id, UpdateClaimTaskDto input, CancellationToken cancellationToken = default)
    {
        var (task, claim) = await GetAsync(id, cancellationToken);
        task.Change(input.Title, input.Description, input.DueAt);
        await _reviewManager.AssignAsync(task, input.AssignedUserId, cancellationToken);
        await _taskRepository.UpdateAsync(task, autoSave: true, cancellationToken);
        return task.ToDto(claim.ClaimNumber, Clock.Now);
    }

    public async Task<ClaimTaskDto> CompleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (task, claim) = await GetForCloseAsync(id, cancellationToken);
        task.Complete(CurrentUser.Id, Clock.Now);
        await _taskRepository.UpdateAsync(task, autoSave: true, cancellationToken);
        return task.ToDto(claim.ClaimNumber, Clock.Now);
    }

    public async Task<ClaimTaskDto> CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (task, claim) = await GetForCloseAsync(id, cancellationToken);
        task.Cancel(CurrentUser.Id, Clock.Now);
        await _taskRepository.UpdateAsync(task, autoSave: true, cancellationToken);
        return task.ToDto(claim.ClaimNumber, Clock.Now);
    }

    /// <summary>Its assignee may close a task; anyone else needs the permission to manage tasks.</summary>
    private async Task<(ClaimTask Task, ClaimFile Claim)> GetForCloseAsync(Guid id, CancellationToken cancellationToken)
    {
        var (task, claim) = await GetAsync(id, cancellationToken);
        if (task.AssignedUserId != CurrentUser.Id)
        {
            await AuthorizationService.CheckAsync(ClaimPermissions.ManageTasks);
        }

        return (task, claim);
    }

    /// <summary>The task, when the user may see its claim or it is assigned to them.</summary>
    private async Task<(ClaimTask Task, ClaimFile Claim)> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.FindAsync(id, cancellationToken: cancellationToken)
                   ?? throw new BusinessException(ExceptionCodes.ClaimTask.NotFound);
        var claim = await _claimRepository.FindAsync(task.ClaimFileId, includeDetails: false, cancellationToken)
                    ?? throw new BusinessException(ExceptionCodes.ClaimTask.NotFound);
        if (task.AssignedUserId != CurrentUser.Id && !await _accessGuard.CanSeeAsync(claim))
        {
            throw new BusinessException(ExceptionCodes.ClaimTask.NotFound);
        }

        return (task, claim);
    }
}
