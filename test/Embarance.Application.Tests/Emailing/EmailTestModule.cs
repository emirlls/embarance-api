using Embarance.Account;
using Embarance.Fakes;
using Embarance.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Account;
using Volo.Abp.Autofac;
using Volo.Abp.Emailing;
using Volo.Abp.Modularity;
using Volo.Abp.TextTemplating.Scriban;
using Volo.Abp.UI.Navigation.Urls;

namespace Embarance.Emailing;

/// <summary>
/// The mail templates and mailers of the host with the real template engine and localization; mails are recorded
/// instead of sent. The web client lives at https://app.test.
/// </summary>
[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpAccountApplicationModule),
    typeof(AbpTextTemplatingScribanModule),
    typeof(EmbaranceDomainSharedModule)
)]
public class EmailTestModule : AbpModule
{
    public const string ClientUrl = "https://app.test";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        EmbaranceEmailing.Configure(context.Services, ClientUrl);
        context.Services.AddSingleton<RecordingEmailSender>();
        context.Services.Replace(ServiceDescriptor.Singleton<IEmailSender>(provider => provider.GetRequiredService<RecordingEmailSender>()));
    }
}
