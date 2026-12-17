using System;

namespace Embarance.Dtos.Platform;

/// <summary>What the registrant signs in with: the organization code and the administrator's user name or e-mail.</summary>
public class OrganizationSignUpResultDto
{
    public Guid OrganizationId { get; set; }
    public string OrganizationCode { get; set; } = default!;
    public string UserName { get; set; } = default!;
}
