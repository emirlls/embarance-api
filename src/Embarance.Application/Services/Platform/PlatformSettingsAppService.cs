using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Embarance.Permissions.Platform;
using Embarance.Settings;
using Embarance.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Settings;

namespace Embarance.Services.Platform;

[Authorize(PlatformPermissions.Settings)]
public class PlatformSettingsAppService : EmbaranceAppService, IPlatformSettingsAppService
{
    private readonly IGlobalSettingWriter _settingWriter;

    public PlatformSettingsAppService(IGlobalSettingWriter settingWriter)
    {
        _settingWriter = settingWriter;
    }

    public async Task<PlatformSettingsDto> GetAsync() => new()
    {
        IsOrganizationSignUpEnabled = await SettingProvider.IsTrueAsync(EmbaranceSettings.OrganizationSignUpEnabled)
    };

    public async Task<PlatformSettingsDto> UpdateAsync(PlatformSettingsDto input)
    {
        await _settingWriter.SetGlobalAsync(EmbaranceSettings.OrganizationSignUpEnabled,
            input.IsOrganizationSignUpEnabled.ToString().ToLowerInvariant());
        return await GetAsync();
    }
}
