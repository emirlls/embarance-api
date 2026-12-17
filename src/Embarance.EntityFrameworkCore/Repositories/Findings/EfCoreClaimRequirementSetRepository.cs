using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.EntityFrameworkCore;
using Embarance.Findings;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Findings;

public class EfCoreClaimRequirementSetRepository
    : EfCoreRepository<IEmbaranceDbContext, ClaimRequirementSet, Guid>, IClaimRequirementSetRepository
{
    public EfCoreClaimRequirementSetRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<ClaimRequirementSet?> FindByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
        => await (await GetQueryableAsync()).FirstOrDefaultAsync(x => x.TenantId == tenantId, GetCancellationToken(cancellationToken));
}
