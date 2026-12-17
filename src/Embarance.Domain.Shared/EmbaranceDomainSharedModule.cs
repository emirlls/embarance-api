using Embarance.Constants;
using Embarance.Localization;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.Validation;
using Volo.Abp.Validation.Localization;
using Volo.Abp.VirtualFileSystem;

namespace Embarance;

[DependsOn(typeof(AbpValidationModule))]
public class EmbaranceDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<EmbaranceDomainSharedModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Add<EmbaranceResource>(LocalizationConstants.DefaultCulture)
                .AddBaseTypes(typeof(AbpValidationResource))
                .AddVirtualJson("/Localization/Embarance");
        });

        Configure<AbpExceptionLocalizationOptions>(options =>
        {
            options.MapCodeNamespace(ExceptionCodes.Namespace, typeof(EmbaranceResource));
        });
    }
}
