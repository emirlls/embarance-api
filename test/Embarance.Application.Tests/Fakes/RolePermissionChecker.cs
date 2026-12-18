using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Embarance.Permissions.Platform;
using Embarance.Permissions.Roles;
using Embarance.Security;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;

namespace Embarance.Fakes;

/// <summary>
/// Grants each test user exactly the permissions of their role preset inside their own organization, as the member
/// permissions do, so authorization runs for real.
/// </summary>
public class RolePermissionChecker : IPermissionChecker
{
    private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;
    private readonly ICurrentTenant _currentTenant;

    public RolePermissionChecker(ICurrentPrincipalAccessor currentPrincipalAccessor, ICurrentTenant currentTenant)
    {
        _currentPrincipalAccessor = currentPrincipalAccessor;
        _currentTenant = currentTenant;
    }

    public Task<bool> IsGrantedAsync(string name) => IsGrantedAsync(_currentPrincipalAccessor.Principal, name);

    public Task<bool> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string name)
        => Task.FromResult(IsGranted(claimsPrincipal, name));

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(string[] names)
        => IsGrantedAsync(_currentPrincipalAccessor.Principal, names);

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string[] names)
    {
        var result = new MultiplePermissionGrantResult();
        foreach (var name in names)
        {
            result.Result[name] = IsGranted(claimsPrincipal, name) ? PermissionGrantResult.Granted : PermissionGrantResult.Prohibited;
        }

        return Task.FromResult(result);
    }

    private bool IsGranted(ClaimsPrincipal? principal, string name)
    {
        var userId = principal?.FindFirst(AbpClaimTypes.UserId)?.Value;
        if (string.Equals(TestUsers.PlatformAdmin.Id.ToString(), userId, StringComparison.OrdinalIgnoreCase))
        {
            return _currentTenant.Id is null && name.StartsWith(PlatformPermissions.GroupName + ".");
        }

        var user = TestUsers.All.FirstOrDefault(u => string.Equals(u.Id.ToString(), userId, StringComparison.OrdinalIgnoreCase));
        return user?.Role is { } role && user.TenantId == _currentTenant.Id && RolePermissionPresets.GetPermissions(role).Contains(name);
    }
}
