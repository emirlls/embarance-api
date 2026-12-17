using System;
using System.Collections.Generic;
using Embarance.Enums;
using Volo.Abp.Application.Dtos;

namespace Embarance.Dtos.Findings;

/// <summary>Something in the claim to look at. Differences are "inceleme gerektiren farklılık", never an accusation.</summary>
public class ClaimFindingDto : EntityDto<Guid>
{
    public Guid ClaimFileId { get; set; }
    public FindingKind Kind { get; set; }
    public string RuleCode { get; set; } = default!;
    public string? FieldKey { get; set; }
    public DocumentCategory? Category { get; set; }
    public FindingSeverity Severity { get; set; }
    public double Confidence { get; set; }
    public List<EvidenceDto> Evidence { get; set; } = [];
    public bool IsActive { get; set; }
    public DateTime DetectedAt { get; set; }
    public DateTime? RetiredAt { get; set; }
    public FindingReviewStatus ReviewStatus { get; set; }
    public string? ReviewNote { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }

    /// <summary>Every decision in order; the last one is the current status.</summary>
    public List<FindingReviewEntryDto> ReviewHistory { get; set; } = [];
}

public class FindingReviewEntryDto
{
    public FindingReviewStatus Status { get; set; }
    public string? Note { get; set; }
    public Guid? UserId { get; set; }
    public DateTime At { get; set; }
}

/// <summary>Where something is stated: a document field (with page and quote) or, with no document, the claim record.</summary>
public class EvidenceDto
{
    public Guid? ClaimDocumentId { get; set; }
    public Guid? DocumentVersionId { get; set; }
    public Guid? ExtractedFieldId { get; set; }
    public DocumentCategory? Category { get; set; }
    public int? PageNumber { get; set; }
    public string? SourceText { get; set; }
    public string? Value { get; set; }
    public bool IsClaimRecord => ClaimDocumentId is null;
}
