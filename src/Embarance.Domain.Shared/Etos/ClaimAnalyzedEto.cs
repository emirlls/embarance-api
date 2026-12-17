using System;
using Volo.Abp.EventBus;

namespace Embarance.Etos;

/// <summary>A claim's findings and summary are up to date.</summary>
[EventName("Embarance.Claims.Analyzed")]
public class ClaimAnalyzedEto
{
    public Guid TenantId { get; set; }
    public Guid ClaimFileId { get; set; }
    public int OpenFindingCount { get; set; }
    public int MissingCount { get; set; }
    public int InconsistencyCount { get; set; }
}
