using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Platform;

public interface IPlatformAnalyticsAppService : IApplicationService
{
    Task<PlatformAnalyticsDto> GetAsync(PlatformPeriodInput input);
}
