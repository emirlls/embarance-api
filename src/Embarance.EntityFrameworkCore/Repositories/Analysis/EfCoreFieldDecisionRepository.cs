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

public class EfCoreFieldDecisionRepository : EfCoreRepository<IEmbaranceDbContext, FieldDecision, Guid>, IFieldDecisionRepository
{
    public EfCoreFieldDecisionRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<List<FieldDecision>> GetByVersionsAsync(IReadOnlyCollection<Guid> documentVersionIds,
        CancellationToken cancellationToken = default)
    {
        if (documentVersionIds.Count == 0)
        {
            return [];
        }

        return await (await GetQueryableAsync())
            .Where(x => documentVersionIds.Contains(x.DocumentVersionId))
            .OrderBy(x => x.DecidedAt)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<FieldDecision>> GetByClaimAsync(Guid claimFileId, CancellationToken cancellationToken = default)
        => await (await GetQueryableAsync())
            .Where(x => x.ClaimFileId == claimFileId)
            .OrderBy(x => x.DecidedAt)
            .ToListAsync(GetCancellationToken(cancellationToken));
}
