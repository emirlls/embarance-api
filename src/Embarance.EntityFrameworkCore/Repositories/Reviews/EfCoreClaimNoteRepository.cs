using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.EntityFrameworkCore;
using Embarance.Reviews;
using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Reviews;

public class EfCoreClaimNoteRepository : EfCoreRepository<IEmbaranceDbContext, ClaimNote, Guid>, IClaimNoteRepository
{
    public EfCoreClaimNoteRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<List<ClaimNote>> GetByClaimAsync(Guid claimFileId, bool includeDeleted = false,
        CancellationToken cancellationToken = default)
    {
        using (includeDeleted ? DataFilter.Disable<ISoftDelete>() : null)
        {
            return await (await GetQueryableAsync())
                .Where(x => x.ClaimFileId == claimFileId)
                .OrderBy(x => x.CreationTime)
                .ToListAsync(GetCancellationToken(cancellationToken));
        }
    }
}
