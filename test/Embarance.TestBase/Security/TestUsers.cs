using System;
using System.Collections.Generic;
using System.Security.Claims;
using Embarance.Enums;
using Volo.Abp.Security.Claims;

namespace Embarance.Security;

/// <summary>Users of two test tenants, each with one tenant role.</summary>
public static class TestUsers
{
    public static readonly Guid TenantA = Guid.Parse("10000000-0000-0000-0000-00000000000a");
    public static readonly Guid TenantB = Guid.Parse("10000000-0000-0000-0000-00000000000b");

    public static readonly TestUser Manager = new(Guid.Parse("a0000000-0000-0000-0000-000000000001"), TenantA, "ayse", EmbaranceRole.ClaimsManager);
    public static readonly TestUser Adjuster = new(Guid.Parse("a0000000-0000-0000-0000-000000000002"), TenantA, "mehmet", EmbaranceRole.ClaimsAdjuster);
    public static readonly TestUser Operator = new(Guid.Parse("a0000000-0000-0000-0000-000000000003"), TenantA, "zeynep", EmbaranceRole.DocumentOperator);
    public static readonly TestUser Auditor = new(Guid.Parse("a0000000-0000-0000-0000-000000000004"), TenantA, "hakan", EmbaranceRole.Auditor);
    public static readonly TestUser OtherTenantManager = new(Guid.Parse("b0000000-0000-0000-0000-000000000001"), TenantB, "elif", EmbaranceRole.ClaimsManager);

    public static readonly TestUser OtherTenantAuditor = new(Guid.Parse("b0000000-0000-0000-0000-000000000002"), TenantB, "deniz", EmbaranceRole.Auditor);

    /// <summary>The platform (host) administrator: no tenant, no tenant role; not part of <see cref="All"/>.</summary>
    public static readonly TestUser PlatformAdmin = new(Guid.Parse("c0000000-0000-0000-0000-000000000001"), null, "admin", null);

    public static readonly IReadOnlyList<TestUser> All = [Manager, Adjuster, Operator, Auditor, OtherTenantManager, OtherTenantAuditor];
}

public sealed record TestUser(Guid Id, Guid? TenantId, string UserName, EmbaranceRole? Role)
{
    public ClaimsPrincipal ToPrincipal()
    {
        var claims = new List<Claim>
        {
            new(AbpClaimTypes.UserId, Id.ToString()),
            new(AbpClaimTypes.UserName, UserName)
        };
        if (TenantId is { } tenantId)
        {
            claims.Add(new Claim(AbpClaimTypes.TenantId, tenantId.ToString()));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Test"));
    }
}
