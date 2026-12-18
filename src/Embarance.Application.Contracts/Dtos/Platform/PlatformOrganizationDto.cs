using System;
using System.Collections.Generic;
using Embarance.Enums;
using Volo.Abp.Application.Dtos;

namespace Embarance.Dtos.Platform;

public class PlatformOrganizationListInput : PagedAndSortedResultRequestDto
{
    /// <summary>Part of the organization's name.</summary>
    public string? Filter { get; set; }
}

public class PlatformOrganizationDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = default!;
    public DateTime CreatedAt { get; set; }

    /// <summary>The first active administrator; null while the organization has none.</summary>
    public string? AdminName { get; set; }
    public string? AdminEmail { get; set; }

    /// <summary>Active members.</summary>
    public int Members { get; set; }
    public int Claims { get; set; }
    public int Documents { get; set; }

    /// <summary>The latest change to a claim or upload of a document; null before the first one.</summary>
    public DateTime? LastActivityAt { get; set; }
}

public class PlatformOrganizationDetailDto : PlatformOrganizationDto
{
    /// <summary>Every membership, removed ones included.</summary>
    public List<PlatformMemberDto> MemberList { get; set; } = [];
}

public class PlatformMemberDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = default!;
    public string? Name { get; set; }
    public string Email { get; set; } = default!;
    public EmbaranceRole Role { get; set; }
    public bool IsActive { get; set; }
    public DateTime JoinedAt { get; set; }
}
