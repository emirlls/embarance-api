using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;

namespace Embarance.MultiTenancy;

/// <summary>
/// Runs after tenant resolution. An account's token names no organization, so ABP would treat it as a platform user
/// everywhere: organization permissions refused, records stamped without their author. Once
/// <see cref="OrganizationMemberTenantResolveContributor"/> has put an authenticated request in an organization, which
/// it does only for an active member, the principal gets that organization too and the request acts as one of its users.
/// </summary>
public class OrganizationMemberClaimsMiddleware : IMiddleware, ITransientDependency
{
    private readonly ICurrentTenant _currentTenant;

    public OrganizationMemberClaimsMiddleware(ICurrentTenant currentTenant)
    {
        _currentTenant = currentTenant;
    }

    public Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (_currentTenant.Id is { } tenantId
            && context.User.Identity?.IsAuthenticated == true
            && context.User.FindFirst(AbpClaimTypes.TenantId) is null)
        {
            context.User.AddIdentity(new ClaimsIdentity([new Claim(AbpClaimTypes.TenantId, tenantId.ToString())]));
        }

        return next(context);
    }
}
