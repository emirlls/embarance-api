using System;
using Embarance.Account;
using Embarance.Services.Members;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Account;
using Volo.Abp.Account.Emailing;
using Volo.Abp.Identity.AspNetCore;
using Volo.Abp.TextTemplating;
using Volo.Abp.UI.Navigation.Urls;
using Volo.Abp.VirtualFileSystem;

namespace Embarance.Emailing;

/// <summary>
/// The mails: branded templates, links into the web client and the services that send them. SMTP itself comes from the
/// Abp.Mailing.* settings (Settings__ environment variables on the server).
/// </summary>
public static class EmbaranceEmailing
{
    /// <summary>The web client in AppUrlOptions; mail links always point there, whatever a request names.</summary>
    public const string AppName = "Embarance";
    public const string LoginUrlName = "Embarance.Login";
    public const string ForgotPasswordUrlName = "Embarance.ForgotPassword";

    /// <summary>A reset link is a password substitute sitting in an inbox; it should not stay valid for ABP's default day.</summary>
    public static readonly TimeSpan PasswordResetLinkLifetime = TimeSpan.FromHours(2);

    public static void Configure(IServiceCollection services, string clientUrl)
    {
        services.Configure<AppUrlOptions>(options =>
        {
            var app = options.Applications[AppName];
            app.RootUrl = clientUrl.TrimEnd('/');
            app.Urls[AccountUrlNames.PasswordReset] = "reset-password";
            app.Urls[LoginUrlName] = "login";
            app.Urls[ForgotPasswordUrlName] = "forgot-password";
        });
        services.Configure<AbpVirtualFileSystemOptions>(options =>
            options.FileSets.AddEmbedded<EmbaranceEmailTemplateDefinitionProvider>(AppName));
        services.Configure<AbpTextTemplatingOptions>(options =>
            options.DefinitionProviders.TryAdd<EmbaranceEmailTemplateDefinitionProvider>());
        services.TryAddTransient<EmbaranceEmailTemplateDefinitionProvider>();
        services.Configure<AbpPasswordResetTokenProviderOptions>(options => options.TokenLifespan = PasswordResetLinkLifetime);

        services.TryAddSingleton<MailSendLimiter>();
        services.TryAddTransient<PasswordResetRecipients>();
        services.RemoveAll<IAccountEmailer>();
        services.AddTransient<IAccountEmailer, EmbaranceAccountEmailer>();
        services.RemoveAll<IMemberMailer>();
        services.AddTransient<IMemberMailer, MemberMailer>();
    }
}
