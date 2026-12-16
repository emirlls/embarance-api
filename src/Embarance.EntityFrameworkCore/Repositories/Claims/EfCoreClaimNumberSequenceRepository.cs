using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Claims;
using Embarance.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Claims;

public class EfCoreClaimNumberSequenceRepository
    : EfCoreRepository<IEmbaranceDbContext, ClaimNumberSequence, Guid>, IClaimNumberSequenceRepository
{
    public EfCoreClaimNumberSequenceRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<ClaimNumberSequence?> FindByYearAsync(int year, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).FirstOrDefaultAsync(x => x.Year == year, GetCancellationToken(cancellationToken));
    }
}
