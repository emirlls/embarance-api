using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Documents;
using Embarance.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Documents;

public class EfCoreClaimDocumentRepository : EfCoreRepository<IEmbaranceDbContext, ClaimDocument, Guid>, IClaimDocumentRepository
{
    public EfCoreClaimDocumentRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<List<ClaimDocument>> GetListByClaimAsync(Guid claimFileId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Include(x => x.Versions)
            .Where(x => x.ClaimFileId == claimFileId)
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public override async Task<IQueryable<ClaimDocument>> WithDetailsAsync()
        => (await GetQueryableAsync()).Include(x => x.Versions);
}
