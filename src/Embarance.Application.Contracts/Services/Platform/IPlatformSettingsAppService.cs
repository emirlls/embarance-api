using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Platform;

public interface IPlatformSettingsAppService : IApplicationService
{
    Task<PlatformSettingsDto> GetAsync();

    Task<PlatformSettingsDto> UpdateAsync(PlatformSettingsDto input);
}
