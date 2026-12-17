using System;
using Volo.Abp.EventBus;

namespace Embarance.Etos;

/// <summary>The page texts of a document version are stored; classification and field extraction start from here.</summary>
[EventName("Embarance.Documents.TextExtracted")]
public class DocumentTextExtractedEto
{
    public Guid TenantId { get; set; }
    public Guid ClaimFileId { get; set; }
    public Guid ClaimDocumentId { get; set; }
    public Guid DocumentVersionId { get; set; }
    public int PageCount { get; set; }
    public bool NeedsReview { get; set; }
}
