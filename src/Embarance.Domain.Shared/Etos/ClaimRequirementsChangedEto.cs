using System;
using Volo.Abp.EventBus;

namespace Embarance.Etos;

/// <summary>The tenant's checklist changed: its open claims are analyzed again.</summary>
[EventName("Embarance.Claims.RequirementsChanged")]
public class ClaimRequirementsChangedEto
{
    public Guid TenantId { get; set; }
}
