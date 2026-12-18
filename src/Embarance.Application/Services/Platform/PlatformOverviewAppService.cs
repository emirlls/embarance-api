using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Embarance.Identity;
using Embarance.Permissions.Platform;
using Embarance.Tenancy;
using Microsoft.AspNetCore.Authorization;

namespace Embarance.Services.Platform;

[Authorize(PlatformPermissions.Overview)]
public class PlatformOverviewAppService : EmbaranceAppService, IPlatformOverviewAppService
{
    private const int TopOrganizations = 10;
    private const int RecentCount = 5;

    private readonly IOrganizationDirectory _organizations;
    private readonly IPlatformAccountDirectory _accounts;
    private readonly PlatformActivity _activity;

    public PlatformOverviewAppService(IOrganizationDirectory organizations, IPlatformAccountDirectory accounts, PlatformActivity activity)
    {
        _organizations = organizations;
        _accounts = accounts;
        _activity = activity;
    }

    public async Task<PlatformOverviewDto> GetAsync(PlatformPeriodInput input)
    {
        var from = Clock.Now.Date.AddDays(1 - input.Days);
        var organizations = await _organizations.GetAllAsync();
        var accounts = await _accounts.GetAllAsync();
        var activity = await _activity.GetByOrganizationAsync();
        var uploads = await _activity.GetUploadsByDayAsync(from);
        var names = organizations.ToDictionary(o => o.Id, o => o.Name);

        return new PlatformOverviewDto
        {
            Organizations = organizations.Count,
            NewOrganizations = organizations.Count(o => o.CreatedAt >= from),
            Accounts = accounts.Count,
            NewAccounts = accounts.Count(a => a.CreationTime >= from),
            Claims = activity.Values.Sum(a => a.Claims),
            Documents = activity.Values.Sum(a => a.Documents),
            DocumentsUploaded = uploads.Values.Sum(),
            UploadsByDay = Enumerable.Range(0, input.Days)
                .Select(i => from.AddDays(i))
                .Select(day => new DailyCountDto { Date = day, Count = uploads.GetValueOrDefault(day) })
                .ToList(),
            ClaimsByOrganization = activity
                .Where(a => a.Value.Claims > 0 && names.ContainsKey(a.Key))
                .OrderByDescending(a => a.Value.Claims).ThenBy(a => names[a.Key])
                .Take(TopOrganizations)
                .Select(a => new OrganizationCountDto { OrganizationId = a.Key, Name = names[a.Key], Count = a.Value.Claims })
                .ToList(),
            RecentOrganizations = organizations.OrderByDescending(o => o.CreatedAt).Take(RecentCount)
                .Select(o => new RecentOrganizationDto { Id = o.Id, Name = o.Name, CreatedAt = o.CreatedAt })
                .ToList(),
            RecentAccounts = accounts.OrderByDescending(a => a.CreationTime).ThenBy(a => a.UserName).Take(RecentCount)
                .Select(a => new RecentAccountDto { Id = a.Id, UserName = a.UserName, Name = PersonName.Of(a), Email = a.Email, CreatedAt = a.CreationTime })
                .ToList()
        };
    }
}
