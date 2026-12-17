using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Embarance.Identity;
using Embarance.Services.Organizations;
using Microsoft.AspNetCore.Authorization;

namespace Embarance.Services.Platform;

/// <summary>
/// The one public service: anyone may ask whether sign-up is open and, while it is, open an account and an
/// organization it administers. Both are opened on the platform side whatever organization header is sent.
/// </summary>
[AllowAnonymous]
public class OrganizationSignUpAppService : EmbaranceAppService, IOrganizationSignUpAppService
{
    private readonly SelfServiceOrganizations _organizations;
    private readonly IPlatformAccountDirectory _accounts;

    public OrganizationSignUpAppService(SelfServiceOrganizations organizations, IPlatformAccountDirectory accounts)
    {
        _organizations = organizations;
        _accounts = accounts;
    }

    public async Task<SignUpStatusDto> GetStatusAsync() => new() { IsEnabled = await _organizations.IsEnabledAsync() };

    public async Task<OrganizationSignUpResultDto> RegisterAsync(OrganizationSignUpDto input)
    {
        using (CurrentTenant.Change(null))
        {
            await _organizations.EnsureCanOpenAsync(input.OrganizationCode);
            var account = await _accounts.CreateAsync(new NewAccount(input.UserName, input.EmailAddress, input.Password));
            var organizationId = await _organizations.OpenAsync(input.OrganizationCode, account.Id);
            return new OrganizationSignUpResultDto
            {
                OrganizationId = organizationId,
                OrganizationCode = input.OrganizationCode,
                UserName = account.UserName
            };
        }
    }
}
