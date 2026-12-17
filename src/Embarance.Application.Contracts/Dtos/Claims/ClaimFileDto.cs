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

    /// <summary>Required documents the claim still lacks (open missing-document findings).</summary>
    public int MissingDocumentCount { get; set; }

    /// <summary>A document waits for review or an inconsistency or unreadable document finding is open.</summary>
    public bool NeedsReview { get; set; }
}
