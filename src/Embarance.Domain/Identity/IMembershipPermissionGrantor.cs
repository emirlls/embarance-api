using System;
using System.Threading.Tasks;
using Embarance.Enums;

namespace Embarance.Identity;

/// <summary>Turns a membership's role into the member's permissions inside that organization.</summary>
public interface IMembershipPermissionGrantor
{
    /// <summary>Grants exactly the role's permissions in the organization and takes back every other one.</summary>
    Task GrantAsync(Guid tenantId, Guid userId, EmbaranceRole role);

    /// <summary>Takes back every organization permission of the account in the organization.</summary>
    Task RevokeAsync(Guid tenantId, Guid userId);
}
