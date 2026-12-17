using System;
using Embarance.Enums;

namespace Embarance.Dtos.Members;

/// <summary>An account's membership in the current organization.</summary>
public class MemberDto
{
    /// <summary>The membership's id.</summary>
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public string UserName { get; set; } = default!;
    public string? Name { get; set; }
    public string? Surname { get; set; }
    public string? Email { get; set; }
    public EmbaranceRole Role { get; set; }
    public bool IsActive { get; set; }
    public DateTime JoinedAt { get; set; }
}
