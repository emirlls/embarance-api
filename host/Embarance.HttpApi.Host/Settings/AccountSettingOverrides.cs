using Volo.Abp.Account.Settings;
using Volo.Abp.Settings;

namespace Embarance.Settings;

/// <summary>
/// The account module's own registration adds a user inside an existing organization: anyone who knows an
/// organization code could join it. Organizations are opened through organization sign-up instead, and members are
/// added by the organization's administrator.
/// </summary>
public class AccountSettingOverrides : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        var selfRegistration = context.GetOrNull(AccountSettingNames.IsSelfRegistrationEnabled);
        if (selfRegistration is not null)
        {
            selfRegistration.DefaultValue = "false";
            selfRegistration.Providers.Clear();
            selfRegistration.Providers.Add(DefaultValueSettingValueProvider.ProviderName);
        }
    }
}
