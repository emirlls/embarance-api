using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;

namespace Embarance.Tenancy;

/// <summary>Reads the organizations from ABP tenant management, which lives on the platform side.</summary>
public class OrganizationDirectory : IOrganizationDirectory, ITransientDependency
{
    private readonly ITenantRepository _tenantRepository;
    private readonly ICurrentTenant _currentTenant;

    public OrganizationDirectory(ITenantRepository tenantRepository, ICurrentTenant currentTenant)
    {
        _tenantRepository = tenantRepository;
        _currentTenant = currentTenant;
    }

    public async Task<List<OrganizationInfo>> GetAllAsync()
    {
        using (_currentTenant.Change(null))
        {
            var tenants = await _tenantRepository.GetListAsync();
            return tenants.Select(t => new OrganizationInfo(t.Id, t.Name, t.CreationTime)).ToList();
        }
    }
}
