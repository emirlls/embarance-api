using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Analysis;

public interface IFieldDecisionRepository : IRepository<FieldDecision, Guid>
{
    /// <summary>The decisions made on the given document versions, oldest first.</summary>
    Task<List<FieldDecision>> GetByVersionsAsync(IReadOnlyCollection<Guid> documentVersionIds, CancellationToken cancellationToken = default);

    /// <summary>Every decision made on the claim's documents, oldest first.</summary>
    Task<List<FieldDecision>> GetByClaimAsync(Guid claimFileId, CancellationToken cancellationToken = default);
}
