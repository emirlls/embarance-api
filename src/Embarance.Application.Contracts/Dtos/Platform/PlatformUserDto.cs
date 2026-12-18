using System;
using System.Collections.Generic;
using Embarance.Enums;
using Volo.Abp.Application.Dtos;

namespace Embarance.Dtos.Platform;

public class PlatformUserListInput : PagedResultRequestDto
{
    /// <summary>Part of the user name, name or e-mail address.</summary>
    public string? Filter { get; set; }

    /// <summary>Only members (active or removed) of this organization.</summary>
    public Guid? OrganizationId { get; set; }
}

public class PlatformUserDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = default!;
    public string? Name { get; set; }
    public string? Surname { get; set; }
    public string Email { get; set; } = default!;

    /// <summary>False when the platform admin disabled the account: it cannot sign in.</summary>
    public bool IsActive { get; set; }
    public bool IsPlatformAdmin { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastSignInAt { get; set; }
    public List<PlatformUserMembershipDto> Organizations { get; set; } = [];
}

public class PlatformUserMembershipDto
{
    public Guid OrganizationId { get; set; }
    public string? OrganizationName { get; set; }
    public EmbaranceRole Role { get; set; }
    public bool IsActive { get; set; }
}
