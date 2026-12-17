using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Claims;

public interface IClaimNumberSequenceRepository : IRepository<ClaimNumberSequence, Guid>
{
    /// <summary>
    /// Atomically takes the next value of the tenant's sequence for <paramref name="year"/>, creating the sequence
    /// (with id <paramref name="newSequenceId"/>) on first use. Concurrent callers wait for each other instead of
    /// failing, and a rolled-back transaction gives its value back.
    /// </summary>
    Task<int> TakeNextValueAsync(Guid tenantId, int year, Guid newSequenceId, CancellationToken cancellationToken = default);
}
