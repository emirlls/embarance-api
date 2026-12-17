using System;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Settings;
using Embarance.Tenancy;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.TenantManagement;

namespace Embarance.Services.Organizations;

/// <summary>
/// Opening an organization without the platform admin: allowed while the platform setting is on, with a code no
/// other organization has. Used by sign-up and by signed-in accounts that open another organization.
/// </summary>
public class SelfServiceOrganizations : ITransientDependency
{
    private readonly ISettingProvider _settingProvider;
    private readonly ITenantRepository _tenantRepository;
    private readonly ITenantNormalizer _tenantNormalizer;
    private readonly IOrganizationProvisioner _provisioner;
    private readonly ICurrentTenant _currentTenant;

    public SelfServiceOrganizations(
        ISettingProvider settingProvider,
        ITenantRepository tenantRepository,
        ITenantNormalizer tenantNormalizer,
        IOrganizationProvisioner provisioner,
        ICurrentTenant currentTenant)
    {
        _settingProvider = settingProvider;
        _tenantRepository = tenantRepository;
        _tenantNormalizer = tenantNormalizer;
        _provisioner = provisioner;
        _currentTenant = currentTenant;
    }

    public async Task<bool> IsEnabledAsync()
    {
        using (_currentTenant.Change(null))
        {
            return await _settingProvider.IsTrueAsync(EmbaranceSettings.OrganizationSignUpEnabled);
        }
    }

    /// <exception cref="BusinessException">Sign-up is closed, or the code is another organization's.</exception>
    public async Task EnsureCanOpenAsync(string code)
    {
        if (!await IsEnabledAsync())
        {
            throw new BusinessException(ExceptionCodes.SignUp.Disabled);
        }

        using (_currentTenant.Change(null))
        {
            if (await _tenantRepository.FindByNameAsync(_tenantNormalizer.NormalizeName(code)!) is not null)
            {
                throw new BusinessException(ExceptionCodes.SignUp.OrganizationCodeTaken);
            }
        }
    }

    /// <summary>Call <see cref="EnsureCanOpenAsync"/> first.</summary>
    public async Task<Guid> OpenAsync(string code, Guid adminUserId)
    {
        using (_currentTenant.Change(null))
        {
            return await _provisioner.OpenAsync(code, adminUserId);
        }
    }
}
