using Volo.Abp.Settings;

namespace Embarance.Settings;

public class EmbaranceSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        // Platform-wide only: an organization cannot decide whether others may sign up.
        context.Add(new SettingDefinition(EmbaranceSettings.OrganizationSignUpEnabled, defaultValue: "true", isVisibleToClients: true)
            .WithProviders(DefaultValueSettingValueProvider.ProviderName, GlobalSettingValueProvider.ProviderName));
    }
}
