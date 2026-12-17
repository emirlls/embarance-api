using System;
using System.Collections.Generic;
using System.Security.Claims;
using Embarance.Enums;
using Volo.Abp.Security.Claims;

namespace Embarance.Security;

/// <summary>Platform accounts, each an active member of one of two test organizations with one role there.</summary>
public static class TestUsers
{
    public static readonly Guid TenantA = Guid.Parse("10000000-0000-0000-0000-00000000000a");
    public static readonly Guid TenantB = Guid.Parse("10000000-0000-0000-0000-00000000000b");

    public static readonly TestUser Manager = new(Guid.Parse("a0000000-0000-0000-0000-000000000001"), TenantA, "ayse", EmbaranceRole.ClaimsManager);
    public static readonly TestUser Adjuster = new(Guid.Parse("a0000000-0000-0000-0000-000000000002"), TenantA, "mehmet", EmbaranceRole.ClaimsAdjuster);
    public static readonly TestUser Operator = new(Guid.Parse("a0000000-0000-0000-0000-000000000003"), TenantA, "zeynep", EmbaranceRole.DocumentOperator);
    public static readonly TestUser Auditor = new(Guid.Parse("a0000000-0000-0000-0000-000000000004"), TenantA, "hakan", EmbaranceRole.Auditor);
    public static readonly TestUser Admin = new(Guid.Parse("a0000000-0000-0000-0000-000000000005"), TenantA, "emir", EmbaranceRole.TenantAdmin);
    public static readonly TestUser OtherTenantManager = new(Guid.Parse("b0000000-0000-0000-0000-000000000001"), TenantB, "elif", EmbaranceRole.ClaimsManager);

    public static readonly TestUser OtherTenantAuditor = new(Guid.Parse("b0000000-0000-0000-0000-000000000002"), TenantB, "deniz", EmbaranceRole.Auditor);

    /// <summary>The platform (host) administrator: no tenant, no tenant role; not part of <see cref="All"/>.</summary>
    public static readonly TestUser OtherTenantAdmin = new(Guid.Parse("b0000000-0000-0000-0000-000000000003"), TenantB, "can", EmbaranceRole.TenantAdmin);

    public static readonly TestUser PlatformAdmin = new(Guid.Parse("c0000000-0000-0000-0000-000000000001"), null, "admin", null);

    public static readonly IReadOnlyList<TestUser> All = [Manager, Adjuster, Operator, Auditor, Admin, OtherTenantManager, OtherTenantAuditor, OtherTenantAdmin];
}

/// <param name="TenantId">The organization the account is a member of; tokens carry none.</param>
public sealed record TestUser(Guid Id, Guid? TenantId, string UserName, EmbaranceRole? Role)
{
    /// <summary>The user as a request in their organization sees them, once membership has put the organization on the principal.</summary>
    public ClaimsPrincipal ToPrincipal()
    {
        var principal = ToAccountPrincipal();
        if (TenantId is { } tenantId)
        {
            ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim(AbpClaimTypes.TenantId, tenantId.ToString()));
        }

        return principal;
    }

    /// <summary>The user as their token carries them: a platform account, with no organization.</summary>
    public ClaimsPrincipal ToAccountPrincipal()
    {
        var claims = new List<Claim>
        {
            new(AbpClaimTypes.UserId, Id.ToString()),
            new(AbpClaimTypes.UserName, UserName)
        };

        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Test"));
    }
}
