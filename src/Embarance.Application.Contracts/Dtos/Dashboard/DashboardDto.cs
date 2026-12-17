using System;
using System.Collections.Generic;
using Embarance.Enums;

namespace Embarance.Dtos.Dashboard;

/// <summary>The claims the user can see, open ones only for the counts.</summary>
public class DashboardDto
{
    public int OpenClaims { get; set; }
    public List<ClaimStatusCountDto> ClaimsByStatus { get; set; } = [];

    /// <summary>Claims with a document waiting for review or an open inconsistency or unreadable document finding.</summary>
    public int ClaimsAwaitingReview { get; set; }

    public int ClaimsMissingDocuments { get; set; }

    /// <summary>Documents whose processing failed for good.</summary>
    public int DocumentsFailed { get; set; }

    public int SlaOverdue { get; set; }

    /// <summary>Open claims whose SLA ends within <see cref="SlaDueSoonHours"/> hours.</summary>
    public int SlaDueSoon { get; set; }

    public int SlaDueSoonHours { get; set; }
    public List<RecentClaimDto> RecentClaims { get; set; } = [];
}

public class ClaimStatusCountDto
{
    public ClaimStatus Status { get; set; }
    public int Count { get; set; }
}

public class RecentClaimDto
{
    public Guid Id { get; set; }
    public string ClaimNumber { get; set; } = default!;
    public ClaimStatus Status { get; set; }
    public ClaimPriority Priority { get; set; }
    public DateTime? SlaDueAt { get; set; }
    public Guid? AssignedUserId { get; set; }
    public DateTime ChangedAt { get; set; }
}
