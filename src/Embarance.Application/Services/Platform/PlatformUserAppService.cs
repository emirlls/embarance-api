using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Dtos.Platform;
using Embarance.Identity;
using Embarance.Permissions.Platform;
using Embarance.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Data;
using Volo.Abp.MultiTenancy;

namespace Embarance.Services.Platform;

[Authorize(PlatformPermissions.Users)]
public class PlatformUserAppService : EmbaranceAppService, IPlatformUserAppService
{
    private readonly IPlatformAccountDirectory _accounts;
    private readonly IOrganizationDirectory _organizations;
    private readonly IOrganizationMembershipRepository _memberships;

    public PlatformUserAppService(
        IPlatformAccountDirectory accounts,
        IOrganizationDirectory organizations,
        IOrganizationMembershipRepository memberships)
    {
        _accounts = accounts;
        _organizations = organizations;
        _memberships = memberships;
    }

    public async Task<PagedResultDto<PlatformUserDto>> GetListAsync(PlatformUserListInput input)
    {
        var memberships = await GetAllMembershipsAsync();
        var byUser = memberships.ToLookup(m => m.UserId);
        var filter = input.Filter?.Trim();
        var accounts = (await _accounts.GetAllAsync())
            .Where(a => string.IsNullOrEmpty(filter)
                || a.UserName.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || a.Email.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || (PersonName.Of(a)?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false))
            .Where(a => input.OrganizationId is null || byUser[a.Id].Any(m => m.TenantId == input.OrganizationId))
            .OrderBy(a => a.UserName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var page = accounts.Skip(input.SkipCount).Take(input.MaxResultCount).ToList();

        var admins = await _accounts.GetPlatformAdminIdsAsync();
        var names = (await _organizations.GetAllAsync()).ToDictionary(o => o.Id, o => o.Name);
        return new PagedResultDto<PlatformUserDto>(accounts.Count, page.Select(a => new PlatformUserDto
        {
            Id = a.Id,
            UserName = a.UserName,
            Name = a.Name,
            Surname = a.Surname,
            Email = a.Email,
            IsActive = a.IsActive,
            IsPlatformAdmin = admins.Contains(a.Id),
            CreatedAt = a.CreationTime,
            LastSignInAt = a.LastSignInTime?.UtcDateTime,
            Organizations = byUser[a.Id]
                .OrderBy(m => names.GetValueOrDefault(m.TenantId!.Value), StringComparer.CurrentCultureIgnoreCase)
                .Select(m => new PlatformUserMembershipDto
                {
                    OrganizationId = m.TenantId!.Value,
                    OrganizationName = names.GetValueOrDefault(m.TenantId!.Value),
                    Role = m.Role,
                    IsActive = m.IsActive
                })
                .ToList()
        }).ToList());
    }

    [Authorize(PlatformPermissions.UsersManage)]
    public async Task DisableAsync(Guid id)
    {
        if (id == CurrentUser.Id)
        {
            throw new BusinessException(ExceptionCodes.Platform.CannotDisableSelf);
        }

        await _accounts.SetActiveAsync(id, false);
    }

    [Authorize(PlatformPermissions.UsersManage)]
    public Task EnableAsync(Guid id) => _accounts.SetActiveAsync(id, true);

    private async Task<List<OrganizationMembership>> GetAllMembershipsAsync()
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await _memberships.GetListAsync();
        }
    }
}
