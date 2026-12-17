using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Dashboard;
using Embarance.Permissions.Claims;
using Embarance.Services.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace Embarance.Controllers.Dashboard;

[Authorize(ClaimPermissions.Default)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route(EmbaranceRemoteServiceConsts.RoutePrefix)]
public class DashboardController : EmbaranceController, IDashboardAppService
{
    private readonly IDashboardAppService _dashboardAppService;

    public DashboardController(IDashboardAppService dashboardAppService)
    {
        _dashboardAppService = dashboardAppService;
    }

    [HttpGet("dashboard")]
    public Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default)
        => _dashboardAppService.GetAsync(cancellationToken);
}
