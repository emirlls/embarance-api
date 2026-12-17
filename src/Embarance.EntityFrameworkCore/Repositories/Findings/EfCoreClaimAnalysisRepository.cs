using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.EntityFrameworkCore;
using Embarance.Enums;
using Embarance.Findings;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Findings;

public class EfCoreClaimAnalysisRepository : EfCoreRepository<IEmbaranceDbContext, ClaimAnalysis, Guid>, IClaimAnalysisRepository
{
    public EfCoreClaimAnalysisRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<ClaimAnalysis?> FindByClaimAsync(Guid claimFileId, CancellationToken cancellationToken = default)
        => await (await GetQueryableAsync()).FirstOrDefaultAsync(x => x.ClaimFileId == claimFileId, GetCancellationToken(cancellationToken));

    public async Task<List<ClaimAnalysis>> GetDueAsync(DateTime now, int maxCount, CancellationToken cancellationToken = default)
        => await (await GetQueryableAsync())
            .Where(x => (x.Status == ClaimAnalysisStatus.Pending && x.DueAt <= now)
                        || (x.Status == ClaimAnalysisStatus.Running && x.LeaseExpiresAt <= now))
            .OrderBy(x => x.DueAt)
            .Take(maxCount)
            .ToListAsync(GetCancellationToken(cancellationToken));

    public async Task<List<ClaimAnalysis>> GetByClaimsAsync(IReadOnlyCollection<Guid> claimFileIds, CancellationToken cancellationToken = default)
        => claimFileIds.Count == 0
            ? []
            : await (await GetQueryableAsync()).Where(x => claimFileIds.Contains(x.ClaimFileId)).ToListAsync(GetCancellationToken(cancellationToken));

    public async Task<List<Guid>> GetOpenClaimIdsAsync(CancellationToken cancellationToken = default)
        => await (await GetDbContextAsync()).ClaimFiles
            .Where(c => c.Status != ClaimStatus.Completed && c.Status != ClaimStatus.Cancelled)
            .Select(c => c.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));

    public async Task<List<(Guid TenantId, Guid ClaimFileId)>> GetOpenClaimsWithoutAnalysisAsync(int maxCount,
        CancellationToken cancellationToken = default)
    {
        var analyses = await GetQueryableAsync();
        var rows = await (await GetDbContextAsync()).ClaimFiles
            .Where(c => c.Status != ClaimStatus.Completed && c.Status != ClaimStatus.Cancelled
                        && !analyses.Any(a => a.ClaimFileId == c.Id))
            .OrderBy(c => c.CreationTime)
            .Select(c => new { c.TenantId, c.Id })
            .Take(maxCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
        return rows.Select(r => (r.TenantId!.Value, r.Id)).ToList();
    }
}
