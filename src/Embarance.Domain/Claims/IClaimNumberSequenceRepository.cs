using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Claims;

public interface IClaimNumberSequenceRepository : IRepository<ClaimNumberSequence, Guid>
{
    /// <summary>The sequence of the current tenant for <paramref name="year"/>, or <c>null</c>.</summary>
    Task<ClaimNumberSequence?> FindByYearAsync(int year, CancellationToken cancellationToken = default);
}
