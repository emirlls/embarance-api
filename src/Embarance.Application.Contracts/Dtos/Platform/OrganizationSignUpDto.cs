using System.ComponentModel.DataAnnotations;
using Embarance.Tenancy;

namespace Embarance.Dtos.Platform;

public class OrganizationSignUpDto
{
    /// <summary>The organization's code, such as <c>leylek-sigorta</c>.</summary>
    [Required]
    [StringLength(OrganizationConstants.CodeMaxLength, MinimumLength = OrganizationConstants.CodeMinLength)]
    [RegularExpression(OrganizationConstants.CodePattern)]
    public string OrganizationCode { get; set; } = default!;

    /// <summary>The new account's user name, unique across the platform.</summary>
    [Required]
    [StringLength(OrganizationConstants.UserNameMaxLength, MinimumLength = OrganizationConstants.UserNameMinLength)]
    [RegularExpression(OrganizationConstants.UserNamePattern)]
    public string UserName { get; set; } = default!;

    [Required]
    [EmailAddress]
    [StringLength(OrganizationConstants.EmailMaxLength)]
    public string EmailAddress { get; set; } = default!;

    /// <summary>Checked against the identity password rules when the account is opened.</summary>
    [Required]
    [StringLength(OrganizationConstants.PasswordMaxLength)]
    public string Password { get; set; } = default!;
}
