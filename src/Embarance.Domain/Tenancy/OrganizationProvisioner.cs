using System;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;

namespace Embarance.Tenancy;

/// <summary>
/// The same steps the platform admin's tenant creation takes: the tenant record, the created event, then the data
/// seed inside the new tenant, which adds the Embarance roles and the administrator with the given e-mail and
/// password. One unit of work: a password the identity rules refuse leaves no tenant behind.
/// </summary>
public class OrganizationProvisioner : IOrganizationProvisioner, ITransientDependency
{
    private const string AdminEmailProperty = "AdminEmail";
    private const string AdminPasswordProperty = "AdminPassword";

    private readonly ITenantManager _tenantManager;
    private readonly ITenantRepository _tenantRepository;
    private readonly IDataSeeder _dataSeeder;
    private readonly IDistributedEventBus _eventBus;
    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public OrganizationProvisioner(
        ITenantManager tenantManager,
        ITenantRepository tenantRepository,
        IDataSeeder dataSeeder,
        IDistributedEventBus eventBus,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _tenantManager = tenantManager;
        _tenantRepository = tenantRepository;
        _dataSeeder = dataSeeder;
        _eventBus = eventBus;
        _currentTenant = currentTenant;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public virtual async Task<Guid> OpenAsync(string code, string adminEmail, string adminPassword)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: false, isTransactional: true);

        var tenant = await _tenantManager.CreateAsync(code);
        await _tenantRepository.InsertAsync(tenant, autoSave: true);

        await _eventBus.PublishAsync(new TenantCreatedEto
        {
            Id = tenant.Id,
            Name = tenant.Name,
            Properties = { { AdminEmailProperty, adminEmail }, { AdminPasswordProperty, adminPassword } }
        });

        using (_currentTenant.Change(tenant.Id, tenant.Name))
        {
            await _dataSeeder.SeedAsync(new DataSeedContext(tenant.Id)
                .WithProperty(AdminEmailProperty, adminEmail)
                .WithProperty(AdminPasswordProperty, adminPassword));
        }

        await unitOfWork.CompleteAsync();
        return tenant.Id;
    }
}
