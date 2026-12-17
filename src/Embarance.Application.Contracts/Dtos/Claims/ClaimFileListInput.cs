using System;
using System.ComponentModel.DataAnnotations;
using Embarance.Enums;
using Volo.Abp.Application.Dtos;

namespace Embarance.Dtos.Claims;

/// <remarks>Sorting: claimNumber, creationTime, incidentDate, priority, status or slaDueAt, optionally followed by asc/desc.</remarks>
public class ClaimFileListInput : PagedAndSortedResultRequestDto
{
    /// <summary>Searches claim number, external reference, policy number, plate and insured name.</summary>
    [StringLength(128)]
    public string? Filter { get; set; }

    public ClaimStatus? Status { get; set; }
    public ClaimPriority? Priority { get; set; }
    public Guid? AssignedUserId { get; set; }
}
