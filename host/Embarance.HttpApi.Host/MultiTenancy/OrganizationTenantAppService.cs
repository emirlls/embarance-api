using System.Threading.Tasks;
using Embarance.Identity;
using Embarance.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.EventBus.Local;
using Volo.Abp.TenantManagement;

namespace Embarance.MultiTenancy;

/// <summary>
/// The platform admin's organization creation. ABP's would seed a user inside the organization; here the
/// administrator is a platform account: the one with the given e-mail address, or a new one with that address as its
/// user name and the given password. Renaming and deleting stay ABP's.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(ITenantAppService), typeof(TenantAppService))]
public class OrganizationTenantAppService : TenantAppService
{
    private readonly IPlatformAccountDirectory _accounts;
    private readonly IOrganizationProvisioner _provisioner;

    public OrganizationTenantAppService(
        ITenantRepository tenantRepository,
        ITenantManager tenantManager,
        IDataSeeder dataSeeder,
        IDistributedEventBus distributedEventBus,
        ILocalEventBus localEventBus,
        IPlatformAccountDirectory accounts,
        IOrganizationProvisioner provisioner)
        : base(tenantRepository, tenantManager, dataSeeder, distributedEventBus, localEventBus)
    {
        _accounts = accounts;
        _provisioner = provisioner;
    }

    [Authorize(TenantManagementPermissions.Tenants.Create)]
    public override async Task<TenantDto> CreateAsync(TenantCreateDto input)
    {
        var account = await _accounts.FindAsync(input.AdminEmailAddress)
            ?? await _accounts.CreateAsync(new NewAccount(input.AdminEmailAddress, input.AdminEmailAddress, input.AdminPassword));
        var tenantId = await _provisioner.OpenAsync(input.Name, account.Id);
        return ObjectMapper.Map<Tenant, TenantDto>(await TenantRepository.GetAsync(tenantId));
    }
}
