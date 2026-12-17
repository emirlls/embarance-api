using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.TenantManagement;

namespace Embarance.Identity;

/// <summary>
/// Gives every existing tenant the roles and permissions added since it was created (a new feature's permission).
/// Only the roles are seeded: the full tenant seed would also recreate a deleted admin user.
/// </summary>
public class TenantRoleSynchronizer : ITransientDependency
{
    private readonly ITenantRepository _tenantRepository;
    private readonly TenantRoleDataSeedContributor _roleSeeder;

    public TenantRoleSynchronizer(ITenantRepository tenantRepository, TenantRoleDataSeedContributor roleSeeder)
    {
        _tenantRepository = tenantRepository;
        _roleSeeder = roleSeeder;
    }

    /// <returns>How many tenants were brought up to date.</returns>
    public async Task<int> SyncAsync()
    {
        var tenants = await _tenantRepository.GetListAsync(includeDetails: false, cancellationToken: default);
        foreach (var tenant in tenants)
        {
            await _roleSeeder.SeedAsync(new DataSeedContext(tenant.Id));
        }

        return tenants.Count;
    }
}
