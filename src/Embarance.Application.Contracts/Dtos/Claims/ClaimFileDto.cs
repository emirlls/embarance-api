using System;
using Embarance.Enums;
using Volo.Abp.Application.Dtos;

namespace Embarance.Dtos.Claims;

/// <summary>A row of the claim list.</summary>
public class ClaimFileDto : EntityDto<Guid>
{
    public string ClaimNumber { get; set; } = default!;
    public string? ExternalReference { get; set; }
    public string? PolicyNumber { get; set; }
    public string? InsuredName { get; set; }
    public string? PlateNumber { get; set; }
    public DateTime? IncidentDate { get; set; }
    public ClaimStatus Status { get; set; }
    public ClaimPriority Priority { get; set; }
    public DateTime? SlaDueAt { get; set; }
    public Guid? AssignedUserId { get; set; }
    public DateTime CreationTime { get; set; }
}
