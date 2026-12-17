using System;
using Embarance.Enums;

namespace Embarance.Dtos.Findings;

public class ReviewQueueItemDto
{
    public Guid ClaimFileId { get; set; }
    public string ClaimNumber { get; set; } = default!;
    public ClaimStatus Status { get; set; }
    public ClaimPriority Priority { get; set; }
    public DateTime? SlaDueAt { get; set; }
    public Guid? AssignedUserId { get; set; }
    public int OpenFindingCount { get; set; }
    public FindingSeverity? HighestSeverity { get; set; }
    public int DocumentsInReview { get; set; }
}
