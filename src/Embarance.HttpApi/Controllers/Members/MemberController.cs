using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Members;
using Embarance.Permissions.Members;
using Embarance.Services.Members;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Embarance.Controllers.Members;

[Authorize(MemberPermissions.Default)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route($"{EmbaranceRemoteServiceConsts.RoutePrefix}/members")]
public class MemberController : EmbaranceController, IMemberAppService
{
    private readonly IMemberAppService _memberAppService;

    public MemberController(IMemberAppService memberAppService)
    {
        _memberAppService = memberAppService;
    }

    [HttpGet]
    public Task<PagedResultDto<MemberDto>> GetListAsync([FromQuery] MemberListInput input, CancellationToken cancellationToken = default)
        => _memberAppService.GetListAsync(input, cancellationToken);

    [HttpPost("accounts")]
    [Authorize(MemberPermissions.Manage)]
    public Task<MemberDto> CreateAccountAsync(MemberAccountCreateDto input, CancellationToken cancellationToken = default)
        => _memberAppService.CreateAccountAsync(input, cancellationToken);

    [HttpPost]
    [Authorize(MemberPermissions.Manage)]
    public Task<MemberDto> AddAsync(MemberAddDto input, CancellationToken cancellationToken = default)
        => _memberAppService.AddAsync(input, cancellationToken);

    [HttpPut("{id:guid}/role")]
    [Authorize(MemberPermissions.Manage)]
    public Task<MemberDto> ChangeRoleAsync(Guid id, MemberRoleDto input, CancellationToken cancellationToken = default)
        => _memberAppService.ChangeRoleAsync(id, input, cancellationToken);

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(MemberPermissions.Manage)]
    public Task<MemberDto> DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
        => _memberAppService.DeactivateAsync(id, cancellationToken);

    [HttpPost("{id:guid}/activate")]
    [Authorize(MemberPermissions.Manage)]
    public Task<MemberDto> ActivateAsync(Guid id, MemberRoleDto input, CancellationToken cancellationToken = default)
        => _memberAppService.ActivateAsync(id, input, cancellationToken);
}
