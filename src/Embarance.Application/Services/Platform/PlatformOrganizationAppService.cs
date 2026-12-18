using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Embarance.Identity;
using Embarance.Permissions.Platform;
using Embarance.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Embarance.Services.Platform;

[Authorize(PlatformPermissions.Organizations)]
public class PlatformOrganizationAppService : EmbaranceAppService, IPlatformOrganizationAppService
{
    private readonly IOrganizationDirectory _organizations;
    private readonly IPlatformAccountDirectory _accounts;
    private readonly IOrganizationMembershipRepository _memberships;
    private readonly PlatformActivity _activity;

    public PlatformOrganizationAppService(
        IOrganizationDirectory organizations,
        IPlatformAccountDirectory accounts,
        IOrganizationMembershipRepository memberships,
        PlatformActivity activity)
    {
        _organizations = organizations;
        _accounts = accounts;
        _memberships = memberships;
        _activity = activity;
    }

    public async Task<PagedResultDto<PlatformOrganizationDto>> GetListAsync(PlatformOrganizationListInput input)
    {
        var filter = input.Filter?.Trim();
        var organizations = (await _organizations.GetAllAsync())
            .Where(o => string.IsNullOrEmpty(filter) || o.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var sorted = Sort(organizations, input.Sorting);
        var page = sorted.Skip(input.SkipCount).Take(input.MaxResultCount).ToList();

        var activity = await _activity.GetByOrganizationAsync();
        var admins = await GetAdminsAsync(page.Select(o => o.Id).ToList());
        return new PagedResultDto<PlatformOrganizationDto>(organizations.Count,
            page.Select(o => Fill(new PlatformOrganizationDto(), o, activity, admins)).ToList());
    }

    public async Task<PlatformOrganizationDetailDto> GetAsync(Guid id)
    {
        var organization = (await _organizations.GetAllAsync()).FirstOrDefault(o => o.Id == id)
            ?? throw new EntityNotFoundException(typeof(OrganizationInfo), id);
        var memberships = await GetMembershipsAsync([id]);
        var accounts = (await _accounts.GetListAsync(memberships.Select(m => m.UserId).ToList())).ToDictionary(a => a.Id);

        var detail = Fill(new PlatformOrganizationDetailDto(), organization, await _activity.GetByOrganizationAsync(),
            FirstAdmins(memberships, accounts));
        detail.MemberList = memberships
            .Where(m => accounts.ContainsKey(m.UserId))
            .OrderByDescending(m => m.IsActive).ThenBy(m => accounts[m.UserId].UserName)
            .Select(m => new PlatformMemberDto
            {
                UserId = m.UserId,
                UserName = accounts[m.UserId].UserName,
                Name = PersonName.Of(accounts[m.UserId]),
                Email = accounts[m.UserId].Email,
                Role = m.Role,
                IsActive = m.IsActive,
                JoinedAt = m.JoinedAt
            })
            .ToList();
        return detail;
    }

    private static IEnumerable<OrganizationInfo> Sort(List<OrganizationInfo> organizations, string? sorting)
        => sorting?.Trim().ToLowerInvariant() switch
        {
            "createdat" or "createdat asc" => organizations.OrderBy(o => o.CreatedAt),
            "createdat desc" => organizations.OrderByDescending(o => o.CreatedAt),
            "name desc" => organizations.OrderByDescending(o => o.Name, StringComparer.CurrentCultureIgnoreCase),
            _ => organizations.OrderBy(o => o.Name, StringComparer.CurrentCultureIgnoreCase)
        };

    private static T Fill<T>(T dto, OrganizationInfo organization, Dictionary<Guid, OrganizationActivity> activity,
        Dictionary<Guid, IdentityUser> admins) where T : PlatformOrganizationDto
    {
        var numbers = activity.GetValueOrDefault(organization.Id) ?? OrganizationActivity.None;
        var admin = admins.GetValueOrDefault(organization.Id);
        dto.Id = organization.Id;
        dto.Name = organization.Name;
        dto.CreatedAt = organization.CreatedAt;
        dto.AdminName = admin is null ? null : PersonName.Of(admin) ?? admin.UserName;
        dto.AdminEmail = admin?.Email;
        dto.Members = numbers.Members;
        dto.Claims = numbers.Claims;
        dto.Documents = numbers.Documents;
        dto.LastActivityAt = numbers.LastActivityAt;
        return dto;
    }

    private async Task<Dictionary<Guid, IdentityUser>> GetAdminsAsync(IReadOnlyCollection<Guid> organizationIds)
    {
        var memberships = await GetMembershipsAsync(organizationIds);
        var accounts = (await _accounts.GetListAsync(memberships.Where(m => m.IsAdmin).Select(m => m.UserId).ToList()))
            .ToDictionary(a => a.Id);
        return FirstAdmins(memberships, accounts);
    }

    /// <summary>Per organization, its longest-standing active administrator.</summary>
    private static Dictionary<Guid, IdentityUser> FirstAdmins(List<OrganizationMembership> memberships, Dictionary<Guid, IdentityUser> accounts)
        => memberships
            .Where(m => m.IsAdmin && accounts.ContainsKey(m.UserId))
            .GroupBy(m => m.TenantId!.Value)
            .ToDictionary(g => g.Key, g => accounts[g.OrderBy(m => m.JoinedAt).First().UserId]);

    private async Task<List<OrganizationMembership>> GetMembershipsAsync(IReadOnlyCollection<Guid> organizationIds)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await _memberships.GetListAsync(m => m.TenantId.HasValue && organizationIds.Contains(m.TenantId.Value));
        }
    }
}
