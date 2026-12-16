using Embarance.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace Embarance;

public abstract class EmbaranceController : AbpControllerBase
{
    protected EmbaranceController()
    {
        LocalizationResource = typeof(EmbaranceResource);
    }
}
