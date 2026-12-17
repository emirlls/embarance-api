using System;
using System.ComponentModel.DataAnnotations;
using Embarance.Constants;
using Embarance.Enums;

namespace Embarance.Dtos.Claims;

/// <summary>The editable data of a claim file, shared by create and update.</summary>
public abstract class ClaimFileDetailsInput
{
    [StringLength(ClaimConstants.ExternalReferenceMaxLength)]
    public string? ExternalReference { get; set; }

    [StringLength(ClaimConstants.PolicyNumberMaxLength)]
    public string? PolicyNumber { get; set; }

    [StringLength(ClaimConstants.InsuredNameMaxLength)]
    public string? InsuredName { get; set; }

    [StringLength(ClaimConstants.PlateNumberMaxLength)]
    public string? PlateNumber { get; set; }

    public DateTime? IncidentDate { get; set; }

    [StringLength(ClaimConstants.IncidentLocationMaxLength)]
    public string? IncidentLocation { get; set; }

    [StringLength(ClaimConstants.DescriptionMaxLength)]
    public string? Description { get; set; }

    [EnumDataType(typeof(ClaimPriority))]
    public ClaimPriority Priority { get; set; } = ClaimPriority.Normal;

    public DateTime? SlaDueAt { get; set; }
}

public class CreateClaimFileDto : ClaimFileDetailsInput
{
}

public class UpdateClaimFileDto : ClaimFileDetailsInput
{
}
