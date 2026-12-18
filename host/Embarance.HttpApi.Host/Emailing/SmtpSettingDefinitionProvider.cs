using Volo.Abp.Emailing;
using Volo.Abp.Settings;

namespace Embarance.Emailing;

/// <summary>
/// The SMTP password (the mail provider's API key) comes in plain text from configuration (an environment variable on
/// the server), not from the encrypted settings table; ABP must not try to decrypt it.
/// </summary>
public class SmtpSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        var password = context.GetOrNull(EmailSettingNames.Smtp.Password);
        if (password is not null)
        {
            password.IsEncrypted = false;
        }
    }
}
