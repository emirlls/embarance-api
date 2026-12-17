using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Embarance.Dtos.Audit;

public class AuditLogListInput : PagedResultRequestDto
{
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public string? UserName { get; set; }
    public string? HttpMethod { get; set; }
    public string? Url { get; set; }
    public int? HttpStatusCode { get; set; }
    public bool? HasException { get; set; }
}

/// <summary>One request to the API. National ids in the address are masked.</summary>
public class AuditLogDto : EntityDto<Guid>
{
    public DateTime ExecutionTime { get; set; }
    public int ExecutionDuration { get; set; }
    public string? UserName { get; set; }
    public string? HttpMethod { get; set; }
    public string? Url { get; set; }
    public int? HttpStatusCode { get; set; }
    public string? ClientIpAddress { get; set; }
    public bool HasException { get; set; }
}

/// <summary>A change to the claim, one of its documents or one of their versions.</summary>
public class EntityChangeDto : EntityDto<Guid>
{
    public DateTime ChangeTime { get; set; }

    /// <summary>Created, Updated or Deleted.</summary>
    public string ChangeType { get; set; } = default!;

    /// <summary>ClaimFile, ClaimDocument or DocumentVersion.</summary>
    public string EntityType { get; set; } = default!;

    public string? EntityId { get; set; }
    public string? UserName { get; set; }
    public List<PropertyChangeDto> PropertyChanges { get; set; } = [];
}

/// <summary>Values as stored (JSON); personal values are masked unless the user may see sensitive data.</summary>
public class PropertyChangeDto
{
    public string PropertyName { get; set; } = default!;
    public string? OriginalValue { get; set; }
    public string? NewValue { get; set; }
}
