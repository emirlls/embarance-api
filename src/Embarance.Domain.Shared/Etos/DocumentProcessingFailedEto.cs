using System;
using Volo.Abp.EventBus;

namespace Embarance.Etos;

/// <summary>Processing of a document version gave up (permanent error or all attempts used).</summary>
[EventName("Embarance.Documents.ProcessingFailed")]
public class DocumentProcessingFailedEto
{
    public Guid TenantId { get; set; }
    public Guid ClaimFileId { get; set; }
    public Guid ClaimDocumentId { get; set; }
    public Guid DocumentVersionId { get; set; }
    public string ErrorCode { get; set; } = default!;
}
