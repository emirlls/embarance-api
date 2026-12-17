using System;
using System.Collections.Generic;
using System.Linq;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Embarance.Findings;

/// <summary>
/// Something in a claim a person should look at: a missing document or field, an unreadable document, or values that
/// differ. It keeps its review decision while analyses come and go; when the claim no longer produces it, it is retired,
/// not deleted, so the decision history stays.
/// </summary>
public class ClaimFinding : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ClaimFileId { get; private set; }
    public FindingKind Kind { get; private set; }
    public string RuleCode { get; private set; } = default!;
    public string? FieldKey { get; private set; }
    public DocumentCategory? Category { get; private set; }
    public string Subject { get; private set; } = default!;
    public string Fingerprint { get; private set; } = default!;
    public FindingSeverity Severity { get; private set; }
    public double Confidence { get; private set; }
    public List<FindingEvidence> Evidence { get; private set; } = [];
    public bool IsActive { get; private set; }
    public DateTime DetectedAt { get; private set; }
    public DateTime? RetiredAt { get; private set; }
    public FindingReviewStatus ReviewStatus { get; private set; }
    public string? ReviewNote { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public DateTime? ReviewedAt { get; private set; }

    /// <summary>Every decision in order, so a later one (a reopening) does not erase why an earlier one was taken.</summary>
    public List<FindingReviewEntry> ReviewHistory { get; private set; } = [];

    protected ClaimFinding()
    {
    }

    internal ClaimFinding(Guid id, Guid tenantId, Guid claimFileId, FindingDraft draft, DateTime now) : base(id)
    {
        TenantId = tenantId;
        ClaimFileId = claimFileId;
        Kind = draft.Kind;
        RuleCode = draft.RuleCode;
        FieldKey = draft.FieldKey;
        Category = draft.Category;
        Subject = Truncate(draft.Subject, FindingConstants.SubjectMaxLength);
        Fingerprint = Truncate(draft.Fingerprint, FindingConstants.FingerprintMaxLength);
        DetectedAt = now;
        Refresh(draft);
    }

    /// <summary>The finding was produced again: its evidence and scores follow the newest analysis.</summary>
    internal void Refresh(FindingDraft draft)
    {
        Severity = draft.Severity;
        Confidence = Math.Clamp(draft.Confidence, 0, 1);
        Evidence = draft.Evidence.ToList();
        IsActive = true;
        RetiredAt = null;
    }

    /// <summary>The claim no longer produces this finding (a document came, a value was corrected).</summary>
    public void Retire(DateTime? now = null)
    {
        if (IsActive)
        {
            IsActive = false;
            RetiredAt = now ?? DateTime.UtcNow;
        }
    }

    /// <summary>A person's decision. Dismissing needs a reason; every decision is kept in <see cref="ReviewHistory"/>.</summary>
    public void Review(FindingReviewStatus status, string? note, Guid? userId, DateTime now)
    {
        if (!IsActive)
        {
            throw new BusinessException(ExceptionCodes.Finding.NotActive);
        }

        if (status == FindingReviewStatus.Dismissed && string.IsNullOrWhiteSpace(note))
        {
            throw new BusinessException(ExceptionCodes.Finding.ReasonRequired);
        }

        ReviewStatus = status;
        ReviewNote = string.IsNullOrWhiteSpace(note) ? null : Check.Length(note.Trim(), nameof(note), FindingConstants.ReviewNoteMaxLength);
        ReviewedByUserId = userId;
        ReviewedAt = now;
        ReviewHistory = [..ReviewHistory, new FindingReviewEntry(status, ReviewNote, userId, now)];
    }

    private static string Truncate(string value, int maxLength) => value.Length <= maxLength ? value : value[..maxLength];
}

/// <summary>One review decision on a finding.</summary>
public sealed record FindingReviewEntry(FindingReviewStatus Status, string? Note, Guid? UserId, DateTime At);
