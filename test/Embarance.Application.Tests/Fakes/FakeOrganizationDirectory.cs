using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Security;
using Embarance.Tenancy;

namespace Embarance.Fakes;

/// <summary>The platform's organizations: the two test organizations and one nobody works in yet.</summary>
public class FakeOrganizationDirectory : IOrganizationDirectory
{
    public static readonly Guid EmptyOrganization = Guid.Parse("10000000-0000-0000-0000-00000000000c");

    public static readonly IReadOnlyList<OrganizationInfo> Organizations =
    [
        new(TestUsers.TenantA, "leylek-sigorta", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
        new(TestUsers.TenantB, "ornek-kasko", new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc)),
        new(EmptyOrganization, "bos-kurum", new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc))
    ];

    public Task<List<OrganizationInfo>> GetAllAsync() => Task.FromResult(Organizations.ToList());
}
