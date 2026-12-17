using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using Volo.Abp.Data;
using Volo.Abp.TenantManagement;
using Xunit;

namespace Embarance.Identity;

public class TenantRoleSynchronizerTests
{
    [Fact]
    public async Task Every_existing_tenant_gets_the_roles_and_permissions_added_since_it_was_created()
    {
        var tenants = new List<Tenant> { NewTenant("a"), NewTenant("b") };
        var repository = Substitute.For<ITenantRepository>();
        repository.GetListAsync(includeDetails: false, cancellationToken: default).ReturnsForAnyArgs(tenants);
        var seeded = new List<Guid?>();
        var roles = Substitute.For<TenantRoleDataSeedContributor>(null, null, null, null, null);
        roles.SeedAsync(Arg.Do<DataSeedContext>(c => seeded.Add(c.TenantId))).Returns(Task.CompletedTask);

        var count = await new TenantRoleSynchronizer(repository, roles).SyncAsync();

        count.ShouldBe(2);
        seeded.ShouldBe([tenants[0].Id, tenants[1].Id]);
    }

    /// <summary>Tenants are made by ABP's tenant manager; its constructor is not public.</summary>
    private static Tenant NewTenant(string name)
        => (Tenant)Activator.CreateInstance(typeof(Tenant), BindingFlags.NonPublic | BindingFlags.Instance, null,
            [Guid.NewGuid(), name, name.ToUpperInvariant()], null)!;
}
