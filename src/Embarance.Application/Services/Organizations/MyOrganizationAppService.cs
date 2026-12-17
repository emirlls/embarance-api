using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Dtos.Organizations;
using Embarance.Enums;
using Embarance.Identity;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.TenantManagement;
using Volo.Abp.Users;

namespace Embarance.Services.Organizations;

/// <summary>Any signed-in account: its own organizations only, read on the platform side.</summary>
[Authorize]
public class MyOrganizationAppService : EmbaranceAppService, IMyOrganizationAppService
{
    private readonly IOrganizationMembershipRepository _membershipRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly SelfServiceOrganizations _organizations;

    public MyOrganizationAppService(
        IOrganizationMembershipRepository membershipRepository,
        ITenantRepository tenantRepository,
        SelfServiceOrganizations organizations)
    {
        _membershipRepository = membershipRepository;
        _tenantRepository = tenantRepository;
        _organizations = organizations;
    }

    public async Task<List<MyOrganizationDto>> GetListAsync()
    {
        using (CurrentTenant.Change(null))
        {
            var organizations = new List<MyOrganizationDto>();
            foreach (var membership in await _membershipRepository.GetActiveOfUserAsync(CurrentUser.GetId()))
            {
                // A deleted organization is gone for its members too.
                if (await _tenantRepository.FindAsync(membership.TenantId!.Value, includeDetails: false) is { } tenant)
                {
                    organizations.Add(new MyOrganizationDto { Id = tenant.Id, Code = tenant.Name, Role = membership.Role });
                }
            }

            return organizations.OrderBy(o => o.Code).ToList();
        }
    }

    public async Task<MyOrganizationDto> CreateAsync(MyOrganizationCreateDto input)
    {
        using (CurrentTenant.Change(null))
        {
            await _organizations.EnsureCanOpenAsync(input.OrganizationCode);
            var id = await _organizations.OpenAsync(input.OrganizationCode, CurrentUser.GetId());
            return new MyOrganizationDto { Id = id, Code = input.OrganizationCode, Role = EmbaranceRole.TenantAdmin };
        }
    }
}
