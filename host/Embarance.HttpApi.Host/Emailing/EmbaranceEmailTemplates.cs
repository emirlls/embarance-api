using Embarance.Localization;
using Volo.Abp.TextTemplating;
using Volo.Abp.TextTemplating.VirtualFiles;

namespace Embarance.Emailing;

public static class EmbaranceEmailTemplates
{
    public const string Layout = "Embarance.Email.Layout";
    public const string PasswordReset = "Embarance.Email.PasswordReset";
    public const string MemberWelcome = "Embarance.Email.MemberWelcome";
}

/// <summary>
/// Branded HTML mails, one template file each. The texts come from the Embarance localization resource (Email:*
/// keys), so a mail is written in the language of the request that caused it.
/// </summary>
public class EmbaranceEmailTemplateDefinitionProvider : TemplateDefinitionProvider
{
    public override void Define(ITemplateDefinitionContext context)
    {
        context.Add(
            new TemplateDefinition(EmbaranceEmailTemplates.Layout, localizationResource: typeof(EmbaranceResource), isLayout: true)
                .WithVirtualFilePath("/Emailing/Templates/Layout.tpl", isInlineLocalized: true),
            new TemplateDefinition(EmbaranceEmailTemplates.PasswordReset, localizationResource: typeof(EmbaranceResource), layout: EmbaranceEmailTemplates.Layout)
                .WithVirtualFilePath("/Emailing/Templates/PasswordReset.tpl", isInlineLocalized: true),
            new TemplateDefinition(EmbaranceEmailTemplates.MemberWelcome, localizationResource: typeof(EmbaranceResource), layout: EmbaranceEmailTemplates.Layout)
                .WithVirtualFilePath("/Emailing/Templates/MemberWelcome.tpl", isInlineLocalized: true));
    }
}
