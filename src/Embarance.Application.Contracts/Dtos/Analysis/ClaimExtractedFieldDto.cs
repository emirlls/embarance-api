using System;
using Embarance.Enums;

namespace Embarance.Dtos.Analysis;

/// <summary>A field extracted from one of the claim's current documents, with the document it came from.</summary>
public class ClaimExtractedFieldDto : ExtractedFieldDto
{
    public Guid ClaimDocumentId { get; set; }

    /// <summary>The document's category now (Unknown until a person or a confident analysis sets it).</summary>
    public DocumentCategory DocumentCategory { get; set; }

    /// <summary>The category the fields were read under; it may differ from the document's while it is uncertain.</summary>
    public DocumentCategory AnalysisCategory { get; set; }

    public bool CategoryNeedsReview { get; set; }
    public int VersionNumber { get; set; }
    public string FileName { get; set; } = default!;
}
