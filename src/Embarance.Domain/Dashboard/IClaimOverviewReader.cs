using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Enums;

namespace Embarance.Dashboard;

/// <summary>
/// How a claim stands at a glance. <see cref="NeedsReview"/> means a person has something to decide: a document waits
/// for review, or an inconsistency or unreadable document finding is open. Missing documents are counted apart: they
/// wait for the customer, not for a reviewer.
/// </summary>
public sealed record ClaimIndicators(int MissingDocuments, int DocumentsInReview, int OpenReviewFindings)
{
    public static readonly ClaimIndicators None = new(0, 0, 0);

    public bool NeedsReview => DocumentsInReview > 0 || OpenReviewFindings > 0;
}

public sealed record RecentClaim(Guid Id, string ClaimNumber, ClaimStatus Status, ClaimPriority Priority, DateTime? SlaDueAt,
    Guid? AssignedUserId, DateTime ChangedAt);

public sealed record ClaimDashboard(
    int OpenClaims,
    IReadOnlyDictionary<ClaimStatus, int> ClaimsByStatus,
    int ClaimsAwaitingReview,
    int ClaimsMissingDocuments,
    int DocumentsFailed,
    int SlaOverdue,
    int SlaDueSoon,
    IReadOnlyList<RecentClaim> RecentClaims);

/// <summary>Reads claim indicators and the dashboard of the current tenant; open claims only for the counts.</summary>
public interface IClaimOverviewReader
{
    Task<IReadOnlyDictionary<Guid, ClaimIndicators>> GetIndicatorsAsync(IReadOnlyCollection<Guid> claimIds,
        CancellationToken cancellationToken = default);

    /// <param name="visibleToUserId">Only claims assigned to this user; <c>null</c> for every claim of the tenant.</param>
    Task<ClaimDashboard> GetDashboardAsync(Guid? visibleToUserId, DateTime now, TimeSpan dueSoonWithin, int recentCount,
        CancellationToken cancellationToken = default);
}
