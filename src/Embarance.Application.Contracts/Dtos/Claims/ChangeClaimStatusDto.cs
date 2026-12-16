using System.ComponentModel.DataAnnotations;
using Embarance.Constants;
using Embarance.Enums;

namespace Embarance.Dtos.Claims;

public class ChangeClaimStatusDto
{
    [EnumDataType(typeof(ClaimStatus))]
    public ClaimStatus Status { get; set; }

    [StringLength(ClaimConstants.StatusNoteMaxLength)]
    public string? Note { get; set; }
}
