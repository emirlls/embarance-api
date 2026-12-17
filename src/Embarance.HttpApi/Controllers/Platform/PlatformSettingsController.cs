using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Embarance.Permissions.Platform;
using Embarance.Services.Platform;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace Embarance.Controllers.Platform;

[Authorize(PlatformPermissions.Settings)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route($"{EmbaranceRemoteServiceConsts.RoutePrefix}/platform-settings")]
public class PlatformSettingsController : EmbaranceController, IPlatformSettingsAppService
{
    private readonly IPlatformSettingsAppService _settingsAppService;

    public PlatformSettingsController(IPlatformSettingsAppService settingsAppService)
    {
        _settingsAppService = settingsAppService;
    }

    [HttpGet]
    public Task<PlatformSettingsDto> GetAsync() => _settingsAppService.GetAsync();

    [HttpPut]
    public Task<PlatformSettingsDto> UpdateAsync(PlatformSettingsDto input) => _settingsAppService.UpdateAsync(input);
}
