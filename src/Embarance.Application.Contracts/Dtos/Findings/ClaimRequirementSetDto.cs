using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Embarance.Enums;

namespace Embarance.Dtos.Findings;

/// <summary>The tenant's checklist: required documents and the fields each must give.</summary>
public class ClaimRequirementSetDto
{
    /// <summary><c>true</c> while the tenant uses the built-in checklist.</summary>
    public bool IsDefault { get; set; }

    public List<DocumentRequirementDto> Documents { get; set; } = [];
}

public class DocumentRequirementDto
{
    [Required]
    public DocumentCategory Category { get; set; }

    public List<string> RequiredFields { get; set; } = [];
}

public class UpdateClaimRequirementSetDto
{
    [Required]
    public List<DocumentRequirementDto> Documents { get; set; } = [];
}
