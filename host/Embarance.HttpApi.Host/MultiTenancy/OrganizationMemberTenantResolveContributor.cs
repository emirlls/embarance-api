using System;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Identity;
using Embarance.Permissions.Platform;
using Embarance.Tenancy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace Embarance.MultiTenancy;

/// <summary>
/// Replaces ABP's <see cref="CurrentUserTenantResolveContributor"/>. Accounts live on the platform side and join
/// organizations through memberships, so their tokens carry no organization; the client picks one with the
/// <c>__tenant</c> header (the organization's id). ABP's contributor would pin every such account to the platform side
/// and ignore the header. This one accepts the header only for an organization the account is an active member of;
/// the platform admin (holding <see cref="PlatformPermissions.VisitOrganizations"/>) may open any organization that
/// exists, read-only (see <see cref="PlatformVisitPermissionValueProvider"/>). Otherwise the request stays on the
/// platform side, where no organization data is visible.
/// </summary>
public class OrganizationMemberTenantResolveContributor : TenantResolveContributorBase
{
    public const string ContributorName = "OrganizationMember";

    public override string Name => ContributorName;

    /// <summary>Puts this contributor in the place of ABP's <see cref="CurrentUserTenantResolveContributor"/>.</summary>
    public static void ReplaceCurrentUserContributor(AbpTenantResolveOptions options)
    {
        var index = options.TenantResolvers.FindIndex(r => r is CurrentUserTenantResolveContributor);
        if (index < 0)
        {
            throw new InvalidOperationException("ABP's current user tenant resolver was not found; the organization resolver cannot replace it.");
        }

        options.TenantResolvers[index] = new OrganizationMemberTenantResolveContributor();
    }

    public override async Task ResolveAsync(ITenantResolveContext context)
    {
        var currentUser = context.ServiceProvider.GetRequiredService<ICurrentUser>();
        if (!currentUser.IsAuthenticated)
        {
            return;
        }

        // A signed-in account's organization is decided here alone; no later contributor may read the header unchecked.
        context.Handled = true;

        if (currentUser.TenantId.HasValue)
        {
            context.TenantIdOrName = currentUser.TenantId.Value.ToString();
            return;
        }

        var requested = GetRequestedTenantId(context.ServiceProvider);
        if (requested is null || currentUser.Id is null)
        {
            return;
        }

        var unitOfWorkManager = context.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        var membershipRepository = context.ServiceProvider.GetRequiredService<IOrganizationMembershipRepository>();
        using var unitOfWork = unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
        var memberships = await membershipRepository.GetActiveOfUserAsync(currentUser.Id.Value);
        await unitOfWork.CompleteAsync();

        if (memberships.Any(m => m.TenantId == requested.Value) || await MayVisitAsync(context.ServiceProvider, requested.Value))
        {
            context.TenantIdOrName = requested.Value.ToString();
        }
    }

    private static async Task<bool> MayVisitAsync(IServiceProvider serviceProvider, Guid organizationId)
    {
        if (!await serviceProvider.GetRequiredService<IPermissionChecker>().IsGrantedAsync(PlatformPermissions.VisitOrganizations))
        {
            return false;
        }

        var organizations = await serviceProvider.GetRequiredService<IOrganizationDirectory>().GetAllAsync();
        return organizations.Any(o => o.Id == organizationId);
    }

    private static Guid? GetRequestedTenantId(IServiceProvider serviceProvider)
    {
        var httpContext = serviceProvider.GetService<IHttpContextAccessor>()?.HttpContext;
        if (httpContext is null)
        {
            return null;
        }

        var tenantKey = serviceProvider.GetRequiredService<IOptions<AbpAspNetCoreMultiTenancyOptions>>().Value.TenantKey;
        var value = httpContext.Request.Headers[tenantKey].FirstOrDefault();
        return Guid.TryParse(value, out var tenantId) ? tenantId : null;
    }
}
