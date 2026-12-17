using System;

namespace Embarance.Dtos.Users;

/// <summary>A colleague to show by name or to assign a claim or task to.</summary>
public class UserLookupDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = default!;
    public string? Name { get; set; }
    public string? Surname { get; set; }
}
