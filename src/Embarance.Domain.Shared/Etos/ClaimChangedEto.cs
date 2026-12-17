using System;
using Volo.Abp.EventBus;

namespace Embarance.Etos;

/// <summary>Something a claim's analysis depends on changed (its record, a document's category or state).</summary>
[EventName("Embarance.Claims.Changed")]
public class ClaimChangedEto
{
    public Guid TenantId { get; set; }
    public Guid ClaimFileId { get; set; }
}
