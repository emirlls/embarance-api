using System;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Embarance.Emailing;
using Embarance.Localization;
using Microsoft.Extensions.Localization;
using Volo.Abp.Account.Emailing;
using Volo.Abp.Account.Localization;
using Volo.Abp.Emailing;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TextTemplating;
using Volo.Abp.UI.Navigation.Urls;

namespace Embarance.Account;

/// <summary>
/// ABP's password reset mail with the Embarance template. The link always leads to the web client's reset page
/// (accounts belong to no organization, so it carries no tenant), whatever application or return address the request
/// named: a link in a mail must never point somewhere a visitor chose.
/// </summary>
public class EmbaranceAccountEmailer : AccountEmailer
{
    private readonly IStringLocalizer<EmbaranceResource> _localizer;

    public EmbaranceAccountEmailer(
        IEmailSender emailSender,
        ITemplateRenderer templateRenderer,
        IStringLocalizer<AccountResource> stringLocalizer,
        IAppUrlProvider appUrlProvider,
        ICurrentTenant currentTenant,
        IStringLocalizer<EmbaranceResource> localizer
    ) : base(emailSender, templateRenderer, stringLocalizer, appUrlProvider, currentTenant)
    {
        _localizer = localizer;
    }

    public override async Task SendPasswordResetLinkAsync(
        IdentityUser user,
        string resetToken,
        string appName,
        string? returnUrl = null,
        string? returnUrlHash = null)
    {
        var url = await AppUrlProvider.GetResetPasswordUrlAsync(EmbaranceEmailing.AppName);
        var link = $"{url}?userId={user.Id}&resetToken={UrlEncoder.Default.Encode(resetToken)}";
        var body = await TemplateRenderer.RenderAsync(EmbaranceEmailTemplates.PasswordReset, new
        {
            link,
            valid_hours = (int)Math.Round(EmbaranceEmailing.PasswordResetLinkLifetime.TotalHours)
        });

        await EmailSender.SendAsync(user.Email, _localizer["Email:PasswordReset:Subject"], body);
    }
}
