using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Reviews;
using Embarance.Permissions.Claims;
using Embarance.Services.Reviews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Embarance.Controllers.Reviews;

[Authorize(ClaimPermissions.Default)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route(EmbaranceRemoteServiceConsts.RoutePrefix)]
public class ClaimTaskController : EmbaranceController, IClaimTaskAppService
{
    private readonly IClaimTaskAppService _taskAppService;

    public ClaimTaskController(IClaimTaskAppService taskAppService)
    {
        _taskAppService = taskAppService;
    }

    [HttpGet("claims/{claimId:guid}/tasks")]
    public Task<ListResultDto<ClaimTaskDto>> GetListAsync(Guid claimId, CancellationToken cancellationToken = default)
        => _taskAppService.GetListAsync(claimId, cancellationToken);

    /// <summary>The current user's tasks (open ones unless a status is given), due soonest first.</summary>
    [HttpGet("tasks")]
    public Task<PagedResultDto<ClaimTaskDto>> GetMyListAsync([FromQuery] GetMyTasksInput input, CancellationToken cancellationToken = default)
        => _taskAppService.GetMyListAsync(input, cancellationToken);

    [HttpPost("claims/{claimId:guid}/tasks")]
    [Authorize(ClaimPermissions.ManageTasks)]
    public Task<ClaimTaskDto> CreateAsync(Guid claimId, CreateClaimTaskDto input, CancellationToken cancellationToken = default)
        => _taskAppService.CreateAsync(claimId, input, cancellationToken);

    [HttpPut("tasks/{id:guid}")]
    [Authorize(ClaimPermissions.ManageTasks)]
    public Task<ClaimTaskDto> UpdateAsync(Guid id, UpdateClaimTaskDto input, CancellationToken cancellationToken = default)
        => _taskAppService.UpdateAsync(id, input, cancellationToken);

    /// <summary>The assignee, or anyone who manages tasks, completes the task.</summary>
    [HttpPost("tasks/{id:guid}/complete")]
    public Task<ClaimTaskDto> CompleteAsync(Guid id, CancellationToken cancellationToken = default)
        => _taskAppService.CompleteAsync(id, cancellationToken);

    [HttpPost("tasks/{id:guid}/cancel")]
    public Task<ClaimTaskDto> CancelAsync(Guid id, CancellationToken cancellationToken = default)
        => _taskAppService.CancelAsync(id, cancellationToken);
}
