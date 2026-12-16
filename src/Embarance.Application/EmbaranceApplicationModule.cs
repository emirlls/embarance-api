using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Embarance;

[DependsOn(
    typeof(EmbaranceDomainModule),
    typeof(EmbaranceApplicationContractsModule),
    typeof(AbpDddApplicationModule)
)]
public class EmbaranceApplicationModule : AbpModule
{
}
