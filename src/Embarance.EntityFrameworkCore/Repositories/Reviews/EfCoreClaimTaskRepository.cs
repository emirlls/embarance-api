using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.EntityFrameworkCore;
using Embarance.Enums;
using Embarance.Reviews;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Reviews;

public class EfCoreClaimTaskRepository : EfCoreRepository<IEmbaranceDbContext, ClaimTask, Guid>, IClaimTaskRepository
{
    public EfCoreClaimTaskRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<List<ClaimTask>> GetByClaimAsync(Guid claimFileId, CancellationToken cancellationToken = default)
        => await (await GetQueryableAsync())
            .Where(x => x.ClaimFileId == claimFileId)
            .OrderBy(x => x.Status).ThenBy(x => x.DueAt == null).ThenBy(x => x.DueAt).ThenBy(x => x.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));

    public async Task<(long TotalCount, List<ClaimTask> Items)> GetAssignedAsync(Guid userId, ClaimTaskStatus? status,
        int skipCount, int maxResultCount, CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync()).Where(x => x.AssignedUserId == userId && (status == null || x.Status == status));
        var total = await query.LongCountAsync(GetCancellationToken(cancellationToken));
        var items = await query
            .OrderBy(x => x.DueAt == null).ThenBy(x => x.DueAt).ThenBy(x => x.CreationTime).ThenBy(x => x.Id)
            .Skip(skipCount).Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
        return (total, items);
    }
}
