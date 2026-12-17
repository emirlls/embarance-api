using System;
using Embarance.Enums;

namespace Embarance.Dtos.Claims;

/// <summary>Something that happened on a claim. Only the properties of its <see cref="Type"/> are set.</summary>
public class ClaimTimelineEntryDto
{
    public DateTime At { get; set; }
    public TimelineEntryType Type { get; set; }
    public Guid? UserId { get; set; }

    /// <summary>The status note, rejection reason, decision note, note text or task title.</summary>
    public string? Text { get; set; }

    public ClaimStatus? FromStatus { get; set; }
    public ClaimStatus? ToStatus { get; set; }
    public Guid? ClaimDocumentId { get; set; }
    public int? VersionNumber { get; set; }
    public string? FileName { get; set; }
    public string? FieldKey { get; set; }
    public FieldDecisionKind? FieldDecision { get; set; }

    /// <summary>The decided value (masked for a sensitive field without the permission).</summary>
    public string? Value { get; set; }

    public Guid? FindingId { get; set; }
    public string? RuleCode { get; set; }
    public FindingReviewStatus? FindingReviewStatus { get; set; }
    public Guid? NoteId { get; set; }
    public Guid? TaskId { get; set; }
}
