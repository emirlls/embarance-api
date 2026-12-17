using System.ComponentModel.DataAnnotations;
using Embarance.Tenancy;

namespace Embarance.Dtos.Organizations;

public class MyOrganizationCreateDto
{
    [Required]
    [StringLength(OrganizationConstants.CodeMaxLength, MinimumLength = OrganizationConstants.CodeMinLength)]
    [RegularExpression(OrganizationConstants.CodePattern)]
    public string OrganizationCode { get; set; } = default!;
}
