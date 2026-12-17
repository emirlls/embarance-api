using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Enums;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Findings;

/// <summary>A claim that waits for a person: open findings and/or documents in review.</summary>
public sealed record ReviewQueueItem(Guid ClaimFileId, string ClaimNumber, ClaimStatus Status, ClaimPriority Priority,
    DateTime? SlaDueAt, Guid? AssignedUserId, int OpenFindingCount, FindingSeverity? HighestSeverity, int DocumentsInReview);

public interface IClaimFindingRepository : IRepository<ClaimFinding, Guid>
{
    Task<List<ClaimFinding>> GetByClaimAsync(Guid claimFileId, bool includeRetired, CancellationToken cancellationToken = default);

    /// <summary>
    /// Open claims with active open findings or documents in review, most severe first, then the nearest SLA.
    /// <paramref name="assignedUserId"/> limits it to one user's claims.
    /// </summary>
    Task<(int TotalCount, List<ReviewQueueItem> Items)> GetReviewQueueAsync(Guid? assignedUserId, int skipCount, int maxResultCount,
        CancellationToken cancellationToken = default);
}
