using System.ComponentModel.DataAnnotations;
using Embarance.Tenancy;

namespace Embarance.Dtos.Platform;

public class OrganizationSignUpDto
{
    /// <summary>The code used to sign in, such as <c>leylek-sigorta</c>.</summary>
    [Required]
    [StringLength(OrganizationConstants.CodeMaxLength, MinimumLength = OrganizationConstants.CodeMinLength)]
    [RegularExpression(OrganizationConstants.CodePattern)]
    public string OrganizationCode { get; set; } = default!;

    [Required]
    [EmailAddress]
    [StringLength(OrganizationConstants.EmailMaxLength)]
    public string EmailAddress { get; set; } = default!;

    /// <summary>Checked against the identity password rules when the administrator is created.</summary>
    [Required]
    [StringLength(OrganizationConstants.PasswordMaxLength)]
    public string Password { get; set; } = default!;
}
