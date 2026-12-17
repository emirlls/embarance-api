using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Dtos.Platform;
using Embarance.Settings;
using Embarance.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.TenantManagement;

namespace Embarance.Services.Platform;

/// <summary>
/// The one public service: anyone may ask whether sign-up is open and, while it is, open an organization. The
/// organization is opened on the platform side whatever organization header the visitor sends.
/// </summary>
[AllowAnonymous]
public class OrganizationSignUpAppService : EmbaranceAppService, IOrganizationSignUpAppService
{
    private readonly IOrganizationProvisioner _provisioner;
    private readonly ITenantRepository _tenantRepository;
    private readonly ITenantNormalizer _tenantNormalizer;
    private readonly AdminPasswordPolicy _passwordPolicy;

    public OrganizationSignUpAppService(
        IOrganizationProvisioner provisioner,
        ITenantRepository tenantRepository,
        ITenantNormalizer tenantNormalizer,
        AdminPasswordPolicy passwordPolicy)
    {
        _provisioner = provisioner;
        _tenantRepository = tenantRepository;
        _tenantNormalizer = tenantNormalizer;
        _passwordPolicy = passwordPolicy;
    }

    public async Task<SignUpStatusDto> GetStatusAsync() => new() { IsEnabled = await IsEnabledAsync() };

    public async Task<OrganizationSignUpResultDto> RegisterAsync(OrganizationSignUpDto input)
    {
        using (CurrentTenant.Change(null))
        {
            if (!await IsEnabledAsync())
            {
                throw new BusinessException(ExceptionCodes.SignUp.Disabled);
            }

            if (await _tenantRepository.FindByNameAsync(_tenantNormalizer.NormalizeName(input.OrganizationCode)!) is not null)
            {
                throw new BusinessException(ExceptionCodes.SignUp.OrganizationCodeTaken);
            }

            await _passwordPolicy.CheckAsync(input.EmailAddress, input.Password);

            var organizationId = await _provisioner.OpenAsync(input.OrganizationCode, input.EmailAddress, input.Password);
            return new OrganizationSignUpResultDto
            {
                OrganizationId = organizationId,
                OrganizationCode = input.OrganizationCode,
                UserName = OrganizationConstants.AdminUserName
            };
        }
    }

    private async Task<bool> IsEnabledAsync()
    {
        using (CurrentTenant.Change(null))
        {
            return await SettingProvider.IsTrueAsync(EmbaranceSettings.OrganizationSignUpEnabled);
        }
    }
}
