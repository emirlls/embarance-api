using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Reports;
using Embarance.Permissions.Reports;
using Embarance.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace Embarance.Controllers.Reports;

[Authorize(ReportPermissions.Default)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route(EmbaranceRemoteServiceConsts.RoutePrefix)]
public class PilotMetricsController : EmbaranceController, IPilotMetricsAppService
{
    private readonly IPilotMetricsAppService _metricsAppService;

    public PilotMetricsController(IPilotMetricsAppService metricsAppService)
    {
        _metricsAppService = metricsAppService;
    }

    [HttpGet("reports/pilot-metrics")]
    public Task<PilotMetricsDto> GetAsync([FromQuery] PilotMetricsInput input, CancellationToken cancellationToken = default)
        => _metricsAppService.GetAsync(input, cancellationToken);
}
