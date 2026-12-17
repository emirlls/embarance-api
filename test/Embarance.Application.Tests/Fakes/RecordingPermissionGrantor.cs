using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Embarance.Enums;
using Embarance.Identity;

namespace Embarance.Fakes;

/// <summary>Records what each member was granted; the test database has no permission tables.</summary>
public class RecordingPermissionGrantor : IMembershipPermissionGrantor
{
    /// <summary>The member's role whose permissions they hold now, or <c>null</c> once revoked.</summary>
    public Dictionary<(Guid TenantId, Guid UserId), EmbaranceRole?> Grants { get; } = [];

    public Task GrantAsync(Guid tenantId, Guid userId, EmbaranceRole role)
    {
        Grants[(tenantId, userId)] = role;
        return Task.CompletedTask;
    }

    public Task RevokeAsync(Guid tenantId, Guid userId)
    {
        Grants[(tenantId, userId)] = null;
        return Task.CompletedTask;
    }
}
