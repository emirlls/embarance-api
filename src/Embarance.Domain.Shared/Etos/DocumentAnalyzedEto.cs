using System;
using Embarance.Enums;
using Volo.Abp.EventBus;

namespace Embarance.Etos;

/// <summary>A document version is classified and its fields are extracted; claim-level analysis starts from here.</summary>
[EventName("Embarance.Documents.Analyzed")]
public class DocumentAnalyzedEto
{
    public Guid TenantId { get; set; }
    public Guid ClaimFileId { get; set; }
    public Guid ClaimDocumentId { get; set; }
    public Guid DocumentVersionId { get; set; }
    public Guid DocumentAnalysisId { get; set; }
    public DocumentCategory Category { get; set; }
    public int FieldCount { get; set; }
    public bool NeedsReview { get; set; }
}
