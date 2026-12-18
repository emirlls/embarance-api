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

[Authorize(PlatformPermissions.Analytics)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route($"{EmbaranceRemoteServiceConsts.RoutePrefix}/platform/analytics")]
public class PlatformAnalyticsController : EmbaranceController, IPlatformAnalyticsAppService
{
    private readonly IPlatformAnalyticsAppService _analyticsAppService;

    public PlatformAnalyticsController(IPlatformAnalyticsAppService analyticsAppService)
    {
        _analyticsAppService = analyticsAppService;
    }

    [HttpGet]
    public Task<PlatformAnalyticsDto> GetAsync([FromQuery] PlatformPeriodInput input) => _analyticsAppService.GetAsync(input);
}
