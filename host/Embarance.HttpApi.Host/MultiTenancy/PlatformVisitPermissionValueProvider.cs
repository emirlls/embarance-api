using System.Security.Claims;
using System.Security.Principal;
using System.Threading.Tasks;
using Embarance.Identity;
using Embarance.Permissions.Platform;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.MultiTenancy;

namespace Embarance.MultiTenancy;

/// <summary>
/// Gives the platform admin the read-only <see cref="PlatformVisitPermissions"/> inside an organization they visit
/// (the tenant resolver let them in). A member of the organization keeps their own role's permissions instead, and
/// outside an organization this provider grants nothing.
/// </summary>
public class PlatformVisitPermissionValueProvider : PermissionValueProvider
{
    public const string ProviderName = "PlatformVisit";

    private readonly ICurrentTenant _currentTenant;
    private readonly IPermissionChecker _permissionChecker;
    private readonly IOrganizationMembershipRepository _memberships;

    public PlatformVisitPermissionValueProvider(
        IPermissionStore permissionStore,
        ICurrentTenant currentTenant,
        IPermissionChecker permissionChecker,
        IOrganizationMembershipRepository memberships) : base(permissionStore)
    {
        _currentTenant = currentTenant;
        _permissionChecker = permissionChecker;
        _memberships = memberships;
    }

    public override string Name => ProviderName;

    public override async Task<PermissionGrantResult> CheckAsync(PermissionValueCheckContext context)
        => PlatformVisitPermissions.All.Contains(context.Permission.Name) && await IsVisitingAsync(context.Principal)
            ? PermissionGrantResult.Granted
            : PermissionGrantResult.Undefined;

    public override async Task<MultiplePermissionGrantResult> CheckAsync(PermissionValuesCheckContext context)
    {
        var result = new MultiplePermissionGrantResult();
        var visiting = await IsVisitingAsync(context.Principal);
        foreach (var permission in context.Permissions)
        {
            result.Result[permission.Name] = visiting && PlatformVisitPermissions.All.Contains(permission.Name)
                ? PermissionGrantResult.Granted
                : PermissionGrantResult.Undefined;
        }

        return result;
    }

    private async Task<bool> IsVisitingAsync(ClaimsPrincipal? principal)
    {
        var userId = principal?.FindUserId();
        if (_currentTenant.Id is null || userId is null || await _memberships.IsActiveMemberAsync(userId.Value))
        {
            return false;
        }

        using (_currentTenant.Change(null))
        {
            return await _permissionChecker.IsGrantedAsync(principal, PlatformPermissions.VisitOrganizations);
        }
    }
}
