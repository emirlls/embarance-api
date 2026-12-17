using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dashboard;
using Embarance.EntityFrameworkCore;
using Embarance.Enums;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Dashboard;

public class EfCoreClaimOverviewReader : IClaimOverviewReader, ITransientDependency
{
    private static readonly ClaimStatus[] ClosedStatuses = [ClaimStatus.Completed, ClaimStatus.Cancelled];
    private static readonly FindingKind[] ReviewKinds = [FindingKind.Inconsistency, FindingKind.UnreadableDocument];

    private readonly IDbContextProvider<IEmbaranceDbContext> _dbContextProvider;

    public EfCoreClaimOverviewReader(IDbContextProvider<IEmbaranceDbContext> dbContextProvider)
    {
        _dbContextProvider = dbContextProvider;
    }

    public async Task<IReadOnlyDictionary<Guid, ClaimIndicators>> GetIndicatorsAsync(IReadOnlyCollection<Guid> claimIds,
        CancellationToken cancellationToken = default)
    {
        if (claimIds.Count == 0)
        {
            return new Dictionary<Guid, ClaimIndicators>();
        }

        var db = await _dbContextProvider.GetDbContextAsync();
        var findings = await db.ClaimFindings
            .Where(f => claimIds.Contains(f.ClaimFileId) && f.IsActive)
            .GroupBy(f => f.ClaimFileId)
            .Select(g => new
            {
                ClaimId = g.Key,
                Missing = g.Count(f => f.Kind == FindingKind.MissingDocument),
                Review = g.Count(f => ReviewKinds.Contains(f.Kind) && f.ReviewStatus == FindingReviewStatus.Open)
            })
            .ToListAsync(cancellationToken);
        var inReview = await db.ClaimDocuments
            .Where(d => claimIds.Contains(d.ClaimFileId) && d.Status == DocumentStatus.NeedsReview)
            .GroupBy(d => d.ClaimFileId)
            .Select(g => new { ClaimId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ClaimId, x => x.Count, cancellationToken);

        return claimIds.Distinct().ToDictionary(id => id, id =>
        {
            var f = findings.FirstOrDefault(x => x.ClaimId == id);
            return new ClaimIndicators(f?.Missing ?? 0, inReview.GetValueOrDefault(id), f?.Review ?? 0);
        });
    }

    public async Task<ClaimDashboard> GetDashboardAsync(Guid? visibleToUserId, DateTime now, TimeSpan dueSoonWithin, int recentCount,
        CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();
        var visible = db.ClaimFiles.Where(c => visibleToUserId == null || c.AssignedUserId == visibleToUserId);
        var open = visible.Where(c => !ClosedStatuses.Contains(c.Status));
        var openIds = open.Select(c => c.Id);
        var dueSoonUntil = now + dueSoonWithin;

        var byStatus = await open.GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);
        var awaitingReview = await open.CountAsync(c =>
            db.ClaimDocuments.Any(d => d.ClaimFileId == c.Id && d.Status == DocumentStatus.NeedsReview)
            || db.ClaimFindings.Any(f => f.ClaimFileId == c.Id && f.IsActive && ReviewKinds.Contains(f.Kind)
                                         && f.ReviewStatus == FindingReviewStatus.Open), cancellationToken);
        var missingDocuments = await open.CountAsync(c =>
            db.ClaimFindings.Any(f => f.ClaimFileId == c.Id && f.IsActive && f.Kind == FindingKind.MissingDocument), cancellationToken);
        var failed = await db.ClaimDocuments.CountAsync(d => openIds.Contains(d.ClaimFileId) && d.Status == DocumentStatus.Failed,
            cancellationToken);
        var overdue = await open.CountAsync(c => c.SlaDueAt != null && c.SlaDueAt < now, cancellationToken);
        var dueSoon = await open.CountAsync(c => c.SlaDueAt != null && c.SlaDueAt >= now && c.SlaDueAt < dueSoonUntil, cancellationToken);
        var recent = await visible
            .OrderByDescending(c => c.LastModificationTime ?? c.CreationTime)
            .Take(recentCount)
            .Select(c => new RecentClaim(c.Id, c.ClaimNumber, c.Status, c.Priority, c.SlaDueAt, c.AssignedUserId,
                c.LastModificationTime ?? c.CreationTime))
            .ToListAsync(cancellationToken);

        return new ClaimDashboard(byStatus.Values.Sum(), byStatus, awaitingReview, missingDocuments, failed, overdue, dueSoon, recent);
    }
}
