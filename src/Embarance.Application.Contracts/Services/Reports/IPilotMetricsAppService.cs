using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Reports;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Reports;

public interface IPilotMetricsAppService : IApplicationService
{
    Task<PilotMetricsDto> GetAsync(PilotMetricsInput input, CancellationToken cancellationToken = default);
}
