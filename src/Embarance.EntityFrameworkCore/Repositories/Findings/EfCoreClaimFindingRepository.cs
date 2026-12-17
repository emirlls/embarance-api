using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Claims;
using Embarance.EntityFrameworkCore;
using Embarance.Enums;
using Embarance.Findings;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Findings;

public class EfCoreClaimFindingRepository : EfCoreRepository<IEmbaranceDbContext, ClaimFinding, Guid>, IClaimFindingRepository
{
    private static readonly ClaimStatus[] ClosedStatuses = [ClaimStatus.Completed, ClaimStatus.Cancelled];

    public EfCoreClaimFindingRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<List<ClaimFinding>> GetByClaimAsync(Guid claimFileId, bool includeRetired, CancellationToken cancellationToken = default)
        => await (await GetQueryableAsync())
            .Where(x => x.ClaimFileId == claimFileId && (includeRetired || x.IsActive))
            .OrderByDescending(x => x.IsActive).ThenByDescending(x => x.Severity).ThenBy(x => x.Kind).ThenBy(x => x.DetectedAt)
            .ToListAsync(GetCancellationToken(cancellationToken));

    public async Task<(int TotalCount, List<ReviewQueueItem> Items)> GetReviewQueueAsync(Guid? assignedUserId, int skipCount,
        int maxResultCount, CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var findings = (await GetQueryableAsync()).Where(f => f.IsActive && f.ReviewStatus == FindingReviewStatus.Open);
        var inReview = dbContext.ClaimDocuments.Where(d => d.Status == DocumentStatus.NeedsReview);

        var query =
            from claim in dbContext.ClaimFiles
            where !ClosedStatuses.Contains(claim.Status) && (assignedUserId == null || claim.AssignedUserId == assignedUserId)
            let open = findings.Count(f => f.ClaimFileId == claim.Id)
            let severity = findings.Where(f => f.ClaimFileId == claim.Id).Max(f => (FindingSeverity?)f.Severity)
            let documents = inReview.Count(d => d.ClaimFileId == claim.Id)
            where open > 0 || documents > 0
            select new
            {
                claim.Id, claim.ClaimNumber, claim.Status, claim.Priority, claim.SlaDueAt, claim.AssignedUserId,
                Open = open, Severity = severity, Documents = documents
            };

        var token = GetCancellationToken(cancellationToken);
        var total = await query.CountAsync(token);
        var rows = await query
            .OrderByDescending(x => x.Severity ?? 0)
            .ThenBy(x => x.SlaDueAt == null)
            .ThenBy(x => x.SlaDueAt)
            .ThenBy(x => x.ClaimNumber)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(token);
        return (total, rows
            .Select(r => new ReviewQueueItem(r.Id, r.ClaimNumber, r.Status, r.Priority, r.SlaDueAt, r.AssignedUserId, r.Open, r.Severity,
                r.Documents))
            .ToList());
    }
}
