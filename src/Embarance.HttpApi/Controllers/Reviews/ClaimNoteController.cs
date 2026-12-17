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
public class ClaimNoteController : EmbaranceController, IClaimNoteAppService
{
    private readonly IClaimNoteAppService _noteAppService;

    public ClaimNoteController(IClaimNoteAppService noteAppService)
    {
        _noteAppService = noteAppService;
    }

    [HttpGet("claims/{claimId:guid}/notes")]
    public Task<ListResultDto<ClaimNoteDto>> GetListAsync(Guid claimId, CancellationToken cancellationToken = default)
        => _noteAppService.GetListAsync(claimId, cancellationToken);

    [HttpPost("claims/{claimId:guid}/notes")]
    [Authorize(ClaimPermissions.AddNotes)]
    public Task<ClaimNoteDto> CreateAsync(Guid claimId, CreateClaimNoteDto input, CancellationToken cancellationToken = default)
        => _noteAppService.CreateAsync(claimId, input, cancellationToken);

    [HttpDelete("notes/{id:guid}")]
    [Authorize(ClaimPermissions.AddNotes)]
    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => _noteAppService.DeleteAsync(id, cancellationToken);
}
