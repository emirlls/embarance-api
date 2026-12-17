using System;
using Embarance.Enums;

namespace Embarance.Dtos.Analysis;

public class ExtractedFieldDto
{
    public Guid Id { get; set; }
    public string Key { get; set; } = default!;
    public FieldType Type { get; set; }

    /// <summary>As written in the document. Masked (all but the last four characters) for a sensitive field without permission.</summary>
    public string Value { get; set; } = default!;

    /// <summary>Comparable form (2026-11-14, 34ABC123, 12450.75, TRY); <c>null</c> when the value is not valid.</summary>
    public string? NormalizedValue { get; set; }

    public double Confidence { get; set; }
    public int PageNumber { get; set; }

    /// <summary>The words on the page the value comes from; <c>null</c> when the value is masked.</summary>
    public string? SourceText { get; set; }

    /// <summary>Position on the page (0..1, top left origin); only for OCR'd pages.</summary>
    public FieldBoxDto? BoundingBox { get; set; }

    public ExtractionMethod Method { get; set; }
    public bool IsSensitive { get; set; }
    public bool IsMasked { get; set; }
    public bool NeedsReview { get; set; }
    public FieldReviewReason ReviewReason { get; set; }
}

public class FieldBoxDto
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
}
