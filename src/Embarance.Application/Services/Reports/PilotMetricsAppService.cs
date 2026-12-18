using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Reports;
using Embarance.Permissions.Reports;
using Embarance.Reports;
using Microsoft.AspNetCore.Authorization;

namespace Embarance.Services.Reports;

[Authorize(ReportPermissions.Default)]
public class PilotMetricsAppService : EmbaranceAppService, IPilotMetricsAppService
{
    private readonly IPilotDataReader _reader;

    public PilotMetricsAppService(IPilotDataReader reader)
    {
        _reader = reader;
    }

    public async Task<PilotMetricsDto> GetAsync(PilotMetricsInput input, CancellationToken cancellationToken = default)
    {
        var data = await _reader.ReadAsync(input.From, input.To, cancellationToken);
        return PilotMetricsMapper.ToDto(PilotReport.Calculate(data), input.From, input.To);
    }
}
