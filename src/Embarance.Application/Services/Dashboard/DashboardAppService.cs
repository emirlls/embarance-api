using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Access;
using Embarance.Dashboard;
using Embarance.Dtos.Dashboard;
using Embarance.Permissions.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Embarance.Services.Dashboard;

[Authorize(ClaimPermissions.Default)]
public class DashboardAppService : EmbaranceAppService, IDashboardAppService
{
    public const int SlaDueSoonHours = 24;
    private const int RecentCount = 8;

    private readonly IClaimOverviewReader _reader;
    private readonly ClaimAccessGuard _accessGuard;

    public DashboardAppService(IClaimOverviewReader reader, ClaimAccessGuard accessGuard)
    {
        _reader = reader;
        _accessGuard = accessGuard;
    }

    public async Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var d = await _reader.GetDashboardAsync(await _accessGuard.GetVisibleToUserIdAsync(), Clock.Now,
            TimeSpan.FromHours(SlaDueSoonHours), RecentCount, cancellationToken);
        return new DashboardDto
        {
            OpenClaims = d.OpenClaims,
            ClaimsByStatus = d.ClaimsByStatus.OrderBy(x => x.Key)
                .Select(x => new ClaimStatusCountDto { Status = x.Key, Count = x.Value }).ToList(),
            ClaimsAwaitingReview = d.ClaimsAwaitingReview,
            ClaimsMissingDocuments = d.ClaimsMissingDocuments,
            DocumentsFailed = d.DocumentsFailed,
            SlaOverdue = d.SlaOverdue,
            SlaDueSoon = d.SlaDueSoon,
            SlaDueSoonHours = SlaDueSoonHours,
            RecentClaims = d.RecentClaims.Select(c => new RecentClaimDto
            {
                Id = c.Id, ClaimNumber = c.ClaimNumber, Status = c.Status, Priority = c.Priority, SlaDueAt = c.SlaDueAt,
                AssignedUserId = c.AssignedUserId, ChangedAt = c.ChangedAt
            }).ToList()
        };
    }
}
