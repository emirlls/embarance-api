using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Dashboard;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Dashboard;

public interface IDashboardAppService : IApplicationService
{
    Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default);
}
