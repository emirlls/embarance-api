using System.Threading.Tasks;
using Embarance.Tenancy;
using Volo.Abp.DependencyInjection;
using Volo.Abp.SettingManagement;

namespace Embarance.Settings;

public class GlobalSettingWriter : IGlobalSettingWriter, ITransientDependency
{
    private readonly ISettingManager _settingManager;

    public GlobalSettingWriter(ISettingManager settingManager)
    {
        _settingManager = settingManager;
    }

    public Task SetGlobalAsync(string name, string? value) => _settingManager.SetGlobalAsync(name, value);
}
