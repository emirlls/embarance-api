using System.ComponentModel.DataAnnotations;
using Embarance.Enums;
using Embarance.Tenancy;

namespace Embarance.Dtos.Members;

/// <summary>Makes an existing account a member of the current organization.</summary>
public class MemberAddDto
{
    [Required]
    [StringLength(OrganizationConstants.EmailMaxLength)]
    public string UserNameOrEmail { get; set; } = default!;

    [EnumDataType(typeof(EmbaranceRole))]
    public EmbaranceRole Role { get; set; }
}
