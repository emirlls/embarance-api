using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Claims;

public interface IClaimFileRepository : IRepository<ClaimFile, Guid>
{
    Task<List<ClaimFile>> GetPagedListAsync(ClaimFileFilter filter, string? sorting, int skipCount, int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<long> GetCountAsync(ClaimFileFilter filter, CancellationToken cancellationToken = default);

    /// <summary>The claim with its status history, or <c>null</c>.</summary>
    Task<ClaimFile?> FindWithHistoryAsync(Guid id, CancellationToken cancellationToken = default);
}
