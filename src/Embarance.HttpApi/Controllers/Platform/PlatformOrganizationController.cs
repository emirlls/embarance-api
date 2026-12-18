using System;
using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Embarance.Permissions.Platform;
using Embarance.Services.Platform;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Embarance.Controllers.Platform;

[Authorize(PlatformPermissions.Organizations)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route($"{EmbaranceRemoteServiceConsts.RoutePrefix}/platform/organizations")]
public class PlatformOrganizationController : EmbaranceController, IPlatformOrganizationAppService
{
    private readonly IPlatformOrganizationAppService _organizationAppService;

    public PlatformOrganizationController(IPlatformOrganizationAppService organizationAppService)
    {
        _organizationAppService = organizationAppService;
    }

    [HttpGet]
    public Task<PagedResultDto<PlatformOrganizationDto>> GetListAsync([FromQuery] PlatformOrganizationListInput input)
        => _organizationAppService.GetListAsync(input);

    [HttpGet("{id:guid}")]
    public Task<PlatformOrganizationDetailDto> GetAsync(Guid id) => _organizationAppService.GetAsync(id);
}
