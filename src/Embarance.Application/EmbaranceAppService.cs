using System;
using System.Threading.Tasks;
using Embarance.Etos;
using Embarance.Localization;
using Volo.Abp.Application.Services;
using Volo.Abp.EventBus.Distributed;

namespace Embarance;

public abstract class EmbaranceAppService : ApplicationService
{
    protected EmbaranceAppService()
    {
        LocalizationResource = typeof(EmbaranceResource);
        ObjectMapperContext = typeof(EmbaranceApplicationModule);
    }

    /// <summary>The claim's analysis depends on what changed: it is asked for again (through the outbox).</summary>
    protected Task PublishClaimChangedAsync(Guid tenantId, Guid claimFileId)
        => LazyServiceProvider.LazyGetRequiredService<IDistributedEventBus>()
            .PublishAsync(new ClaimChangedEto { TenantId = tenantId, ClaimFileId = claimFileId });
}
