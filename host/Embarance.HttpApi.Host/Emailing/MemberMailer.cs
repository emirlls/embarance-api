using System;
using System.Threading.Tasks;
using Embarance.Localization;
using Embarance.Services.Members;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Volo.Abp.Emailing;
using Volo.Abp.TextTemplating;
using Volo.Abp.UI.Navigation.Urls;

namespace Embarance.Emailing;

/// <summary>
/// The welcome mail of a new member: who added it, to which organization, with which role, and the sign-in page. A
/// failure is logged, not thrown: the membership is already saved and the admin can tell the member themselves.
/// </summary>
public class MemberMailer : IMemberMailer
{
    private readonly IEmailSender _emailSender;
    private readonly ITemplateRenderer _templateRenderer;
    private readonly IStringLocalizer<EmbaranceResource> _localizer;
    private readonly IAppUrlProvider _appUrlProvider;
    private readonly ILogger<MemberMailer> _logger;

    public MemberMailer(
        IEmailSender emailSender,
        ITemplateRenderer templateRenderer,
        IStringLocalizer<EmbaranceResource> localizer,
        IAppUrlProvider appUrlProvider,
        ILogger<MemberMailer> logger)
    {
        _emailSender = emailSender;
        _templateRenderer = templateRenderer;
        _localizer = localizer;
        _appUrlProvider = appUrlProvider;
        _logger = logger;
    }

    public async Task SendWelcomeAsync(MemberWelcome welcome)
    {
        try
        {
            var organization = welcome.OrganizationName ?? "";
            var role = _localizer[$"Role:{welcome.Role}"].Value;
            var body = await _templateRenderer.RenderAsync(EmbaranceEmailTemplates.MemberWelcome, new
            {
                introduction = _localizer["Email:MemberWelcome:Introduction",
                    Escape(welcome.AddedBy), Escape(organization), Escape(role)].Value,
                user_name = welcome.UserName,
                is_new_account = welcome.IsNewAccount,
                sign_in_link = await _appUrlProvider.GetUrlAsync(EmbaranceEmailing.AppName, EmbaranceEmailing.LoginUrlName),
                forgot_password_link = await _appUrlProvider.GetUrlAsync(EmbaranceEmailing.AppName, EmbaranceEmailing.ForgotPasswordUrlName)
            });

            await _emailSender.SendAsync(welcome.Email, _localizer["Email:MemberWelcome:Subject", organization], body);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "The welcome mail of member {UserId} in organization {OrganizationId} could not be sent.",
                welcome.UserId, welcome.OrganizationId);
        }
    }

    /// <summary>Only the characters HTML gives a meaning; letters such as ö or ş stay readable in the source.</summary>
    private static string Escape(string text) => text
        .Replace("&", "&amp;")
        .Replace("<", "&lt;")
        .Replace(">", "&gt;")
        .Replace("\"", "&quot;")
        .Replace("'", "&#39;");
}
