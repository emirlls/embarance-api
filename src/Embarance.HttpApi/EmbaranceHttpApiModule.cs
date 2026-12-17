using Embarance.ExceptionHandling;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace Embarance;

[DependsOn(
    typeof(EmbaranceApplicationContractsModule),
    typeof(AbpAspNetCoreMvcModule)
)]
public class EmbaranceHttpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpExceptionHttpStatusCodeOptions>(options =>
        {
            foreach (var (code, status) in EmbaranceHttpStatusCodes.All)
            {
                options.Map(code, status);
            }
        });
    }
}
