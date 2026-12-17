using System.ComponentModel.DataAnnotations;
using Embarance.Enums;
using Embarance.Tenancy;

namespace Embarance.Dtos.Members;

/// <summary>Opens a new account and makes it a member of the current organization.</summary>
public class MemberAccountCreateDto
{
    [Required]
    [StringLength(OrganizationConstants.UserNameMaxLength, MinimumLength = OrganizationConstants.UserNameMinLength)]
    [RegularExpression(OrganizationConstants.UserNamePattern)]
    public string UserName { get; set; } = default!;

    [Required]
    [EmailAddress]
    [StringLength(OrganizationConstants.EmailMaxLength)]
    public string Email { get; set; } = default!;

    [StringLength(OrganizationConstants.NameMaxLength)]
    public string? Name { get; set; }

    [StringLength(OrganizationConstants.NameMaxLength)]
    public string? Surname { get; set; }

    [Required]
    [StringLength(OrganizationConstants.PasswordMaxLength)]
    public string Password { get; set; } = default!;

    [EnumDataType(typeof(EmbaranceRole))]
    public EmbaranceRole Role { get; set; }
}
