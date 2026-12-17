using System;
using System.Collections.Generic;
using Embarance.Enums;

namespace Embarance.Dtos.Analysis;

/// <summary>The category and extracted fields of a document version. Suggestions for review, not decisions.</summary>
public class DocumentAnalysisDto
{
    public Guid Id { get; set; }
    public Guid ClaimDocumentId { get; set; }
    public int VersionNumber { get; set; }

    /// <summary>The predicted (or person-confirmed) category; applied to the document only when confident.</summary>
    public DocumentCategory Category { get; set; }

    public double CategoryConfidence { get; set; }
    public ClassificationMethod ClassificationMethod { get; set; }
    public bool CategoryNeedsReview { get; set; }

    /// <summary>The category, a field, or the page text quality needs a person's look.</summary>
    public bool NeedsReview { get; set; }

    public string ModelName { get; set; } = default!;
    public string PromptVersion { get; set; } = default!;
    public DateTime CreationTime { get; set; }
    public List<ExtractedFieldDto> Fields { get; set; } = [];
}
