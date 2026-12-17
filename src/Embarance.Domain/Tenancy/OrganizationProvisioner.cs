using System;
using System.Threading.Tasks;
using Embarance.Enums;
using Embarance.Identity;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;

namespace Embarance.Tenancy;

/// <summary>
/// The tenant record and the administrator's membership, in one unit of work. Nothing else is seeded inside the
/// organization: accounts live on the platform side, so the organization gets no users or roles of its own.
/// </summary>
public class OrganizationProvisioner : IOrganizationProvisioner, ITransientDependency
{
    private readonly ITenantManager _tenantManager;
    private readonly ITenantRepository _tenantRepository;
    private readonly MembershipManager _membershipManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public OrganizationProvisioner(
        ITenantManager tenantManager,
        ITenantRepository tenantRepository,
        MembershipManager membershipManager,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _tenantManager = tenantManager;
        _tenantRepository = tenantRepository;
        _membershipManager = membershipManager;
        _currentTenant = currentTenant;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public virtual async Task<Guid> OpenAsync(string code, Guid adminUserId)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: false, isTransactional: true);
        Tenant tenant;
        using (_currentTenant.Change(null))
        {
            tenant = await _tenantManager.CreateAsync(code);
            await _tenantRepository.InsertAsync(tenant, autoSave: true);
        }

        using (_currentTenant.Change(tenant.Id, tenant.Name))
        {
            await _membershipManager.AddAsync(adminUserId, EmbaranceRole.TenantAdmin);
        }

        await unitOfWork.CompleteAsync();
        return tenant.Id;
    }
}
