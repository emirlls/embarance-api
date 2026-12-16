using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace Embarance;

[DependsOn(
    typeof(EmbaranceApplicationContractsModule),
    typeof(AbpAspNetCoreMvcModule)
)]
public class EmbaranceHttpApiModule : AbpModule
{
}
