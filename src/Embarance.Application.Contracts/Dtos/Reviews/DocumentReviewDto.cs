using System;
using System.Collections.Generic;
using Embarance.Dtos.Analysis;
using Embarance.Enums;

namespace Embarance.Dtos.Reviews;

/// <summary>The fields of a document's current version as people decided them, next to what the model read.</summary>
public class DocumentReviewDto
{
    public Guid ClaimDocumentId { get; set; }
    public int VersionNumber { get; set; }
    public DocumentStatus Status { get; set; }
    public DocumentCategory Category { get; set; }
    public bool IsCategoryConfirmed { get; set; }

    /// <summary>The model was unsure of the category and nobody has chosen one.</summary>
    public bool CategoryNeedsReview { get; set; }

    public DateTime? ReviewCompletedAt { get; set; }
    public Guid? ReviewCompletedByUserId { get; set; }
    public List<ReviewedFieldDto> Fields { get; set; } = [];
}

public class ReviewedFieldDto
{
    public string Key { get; set; } = default!;
    public FieldType Type { get; set; }

    /// <summary>The value the claim uses: the newest decision's, else the model's; <c>null</c> once rejected.</summary>
    public string? Value { get; set; }

    public string? NormalizedValue { get; set; }
    public double Confidence { get; set; }

    /// <summary>The model's field; <c>null</c> for a value a person added.</summary>
    public Guid? ExtractedFieldId { get; set; }

    /// <summary>What the model read, unchanged by any decision.</summary>
    public string? ModelValue { get; set; }

    public string? ModelNormalizedValue { get; set; }
    public int? PageNumber { get; set; }
    public string? SourceText { get; set; }
    public FieldBoxDto? BoundingBox { get; set; }
    public bool IsSensitive { get; set; }
    public bool IsMasked { get; set; }

    /// <summary>The model was unsure and nobody has decided yet.</summary>
    public bool NeedsReview { get; set; }

    public FieldReviewReason ReviewReason { get; set; }
    public FieldDecisionKind? Decision { get; set; }

    /// <summary>Every decision on the field, oldest first.</summary>
    public List<FieldDecisionDto> Decisions { get; set; } = [];
}

public class FieldDecisionDto
{
    public Guid Id { get; set; }
    public FieldDecisionKind Kind { get; set; }
    public string? Value { get; set; }
    public string? NormalizedValue { get; set; }
    public string? Note { get; set; }
    public Guid? DecidedByUserId { get; set; }
    public DateTime DecidedAt { get; set; }
}
