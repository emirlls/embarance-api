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

[Authorize(PlatformPermissions.Overview)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route($"{EmbaranceRemoteServiceConsts.RoutePrefix}/platform/overview")]
public class PlatformOverviewController : EmbaranceController, IPlatformOverviewAppService
{
    private readonly IPlatformOverviewAppService _overviewAppService;

    public PlatformOverviewController(IPlatformOverviewAppService overviewAppService)
    {
        _overviewAppService = overviewAppService;
    }

    [HttpGet]
    public Task<PlatformOverviewDto> GetAsync([FromQuery] PlatformPeriodInput input) => _overviewAppService.GetAsync(input);
}
