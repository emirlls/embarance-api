using System;
using Embarance.Enums;

namespace Embarance.Dtos.Organizations;

/// <summary>An organization the signed-in account is an active member of.</summary>
public class MyOrganizationDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = default!;
    public EmbaranceRole Role { get; set; }
}
