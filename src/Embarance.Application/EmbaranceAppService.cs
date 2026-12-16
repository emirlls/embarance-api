using Embarance.Localization;
using Volo.Abp.Application.Services;

namespace Embarance;

public abstract class EmbaranceAppService : ApplicationService
{
    protected EmbaranceAppService()
    {
        LocalizationResource = typeof(EmbaranceResource);
        ObjectMapperContext = typeof(EmbaranceApplicationModule);
    }
}
