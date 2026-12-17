using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Enums;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Reviews;

public interface IClaimTaskRepository : IRepository<ClaimTask, Guid>
{
    Task<List<ClaimTask>> GetByClaimAsync(Guid claimFileId, CancellationToken cancellationToken = default);

    /// <summary>A user's tasks in the given state, those due soonest first (no due date last).</summary>
    Task<(long TotalCount, List<ClaimTask> Items)> GetAssignedAsync(Guid userId, ClaimTaskStatus? status, int skipCount,
        int maxResultCount, CancellationToken cancellationToken = default);
}
