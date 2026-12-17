using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Claims;
using Embarance.Permissions.Claims;
using Embarance.Services.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Embarance.Controllers.Claims;

[Authorize(ClaimPermissions.Default)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route($"{EmbaranceRemoteServiceConsts.RoutePrefix}/claims")]
public class ClaimFileController : EmbaranceController, IClaimFileAppService
{
    private readonly IClaimFileAppService _claimFileAppService;

    public ClaimFileController(IClaimFileAppService claimFileAppService)
    {
        _claimFileAppService = claimFileAppService;
    }

    /// <summary>Claims the user may see, paged, filtered and sorted.</summary>
    [HttpGet]
    public Task<PagedResultDto<ClaimFileDto>> GetListAsync([FromQuery] ClaimFileListInput input, CancellationToken cancellationToken = default)
        => _claimFileAppService.GetListAsync(input, cancellationToken);

    [HttpGet("{id:guid}")]
    public Task<ClaimFileDetailDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => _claimFileAppService.GetAsync(id, cancellationToken);

    /// <summary>Creates a draft claim with the tenant's next claim number.</summary>
    [HttpPost]
    [Authorize(ClaimPermissions.Create)]
    public Task<ClaimFileDetailDto> CreateAsync([FromBody] CreateClaimFileDto input, CancellationToken cancellationToken = default)
        => _claimFileAppService.CreateAsync(input, cancellationToken);

    [HttpPut("{id:guid}")]
    [Authorize(ClaimPermissions.Update)]
    public Task<ClaimFileDetailDto> UpdateAsync(Guid id, [FromBody] UpdateClaimFileDto input, CancellationToken cancellationToken = default)
        => _claimFileAppService.UpdateAsync(id, input, cancellationToken);

    [HttpPost("{id:guid}/assign")]
    [Authorize(ClaimPermissions.Assign)]
    public Task<ClaimFileDetailDto> AssignAsync(Guid id, [FromBody] AssignClaimFileDto input, CancellationToken cancellationToken = default)
        => _claimFileAppService.AssignAsync(id, input, cancellationToken);

    /// <summary>Moves the claim to another status; invalid transitions answer 409.</summary>
    [HttpPost("{id:guid}/change-status")]
    [Authorize(ClaimPermissions.ChangeStatus)]
    public Task<ClaimFileDetailDto> ChangeStatusAsync(Guid id, [FromBody] ChangeClaimStatusDto input, CancellationToken cancellationToken = default)
        => _claimFileAppService.ChangeStatusAsync(id, input, cancellationToken);

    [HttpGet("{id:guid}/timeline")]
    public Task<ListResultDto<ClaimTimelineEntryDto>> GetTimelineAsync(Guid id, CancellationToken cancellationToken = default)
        => _claimFileAppService.GetTimelineAsync(id, cancellationToken);
}
