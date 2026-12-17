using System;

namespace Embarance.Dtos.Claims;

public class AssignClaimFileDto
{
    /// <summary>The user to work on the claim; <c>null</c> returns it to the team queue.</summary>
    public Guid? UserId { get; set; }
}
