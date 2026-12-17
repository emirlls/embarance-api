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

        var queryable = await GetQueryableAsync();
        // The newest run of each version: no newer run of the same version exists.
        return await queryable
            .Include(x => x.Fields)
            .Where(x => documentVersionIds.Contains(x.DocumentVersionId)
                        && !queryable.Any(newer => newer.DocumentVersionId == x.DocumentVersionId
                                                   && newer.CreationTime > x.CreationTime))
            .AsSplitQuery()
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
