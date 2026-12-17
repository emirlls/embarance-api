using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Analysis;

public class EfCoreDocumentAnalysisRepository
    : EfCoreRepository<IEmbaranceDbContext, DocumentAnalysis, Guid>, IDocumentAnalysisRepository
{
    public EfCoreDocumentAnalysisRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<DocumentAnalysis>> WithDetailsAsync()
        => (await GetQueryableAsync()).Include(x => x.Fields);

    public async Task<List<DocumentAnalysis>> GetLatestByVersionsAsync(IReadOnlyCollection<Guid> documentVersionIds,
        CancellationToken cancellationToken = default)
    {
        if (documentVersionIds.Count == 0)
        {
            return [];
        }

        // A version has a handful of runs (one per reprocess), so the newest is picked in memory; equal times
        // (two runs in the same instant) are settled by id instead of returning both.
        var runs = await (await GetQueryableAsync())
            .Where(x => documentVersionIds.Contains(x.DocumentVersionId))
            .Select(x => new { x.Id, x.DocumentVersionId, x.CreationTime })
            .ToListAsync(GetCancellationToken(cancellationToken));
        var latestIds = runs
            .GroupBy(x => x.DocumentVersionId)
            .Select(g => g.OrderByDescending(x => x.CreationTime).ThenByDescending(x => x.Id).First().Id)
            .ToList();

        return await (await GetQueryableAsync())
            .Include(x => x.Fields)
            .Where(x => latestIds.Contains(x.Id))
            .AsSplitQuery()
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
