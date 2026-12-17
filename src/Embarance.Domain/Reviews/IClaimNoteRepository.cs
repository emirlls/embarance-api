using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Reviews;

public interface IClaimNoteRepository : IRepository<ClaimNote, Guid>
{
    /// <summary>The claim's notes, oldest first; deleted ones only with <paramref name="includeDeleted"/>.</summary>
    Task<List<ClaimNote>> GetByClaimAsync(Guid claimFileId, bool includeDeleted = false, CancellationToken cancellationToken = default);
}
