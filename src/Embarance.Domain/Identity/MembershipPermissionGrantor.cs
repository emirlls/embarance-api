using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Enums;
using Embarance.Permissions.Roles;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.PermissionManagement;

namespace Embarance.Identity;

/// <summary>Stores the role's permissions with ABP permission management as user grants inside the organization.</summary>
public class MembershipPermissionGrantor : IMembershipPermissionGrantor, ITransientDependency
{
    private static readonly IReadOnlyList<string> OrganizationPermissions = Enum.GetValues<EmbaranceRole>()
        .SelectMany(RolePermissionPresets.GetPermissions)
        .Distinct()
        .ToList();

    private readonly IPermissionManager _permissionManager;
    private readonly ICurrentTenant _currentTenant;

    public MembershipPermissionGrantor(IPermissionManager permissionManager, ICurrentTenant currentTenant)
    {
        _permissionManager = permissionManager;
        _currentTenant = currentTenant;
    }

    public Task GrantAsync(Guid tenantId, Guid userId, EmbaranceRole role)
    {
        var granted = RolePermissionPresets.GetPermissions(role).ToHashSet();
        return SetAsync(tenantId, userId, granted.Contains);
    }

    public Task RevokeAsync(Guid tenantId, Guid userId) => SetAsync(tenantId, userId, _ => false);

    private async Task SetAsync(Guid tenantId, Guid userId, Func<string, bool> isGranted)
    {
        using (_currentTenant.Change(tenantId))
        {
            foreach (var permission in OrganizationPermissions)
            {
                await _permissionManager.SetAsync(permission, UserPermissionValueProvider.ProviderName, userId.ToString(),
                    isGranted(permission));
            }
        }
    }
}
