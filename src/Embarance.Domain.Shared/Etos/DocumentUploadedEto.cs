using System;
using Embarance.Enums;
using Volo.Abp.EventBus;

namespace Embarance.Etos;

/// <summary>
/// Published (through the outbox) when a document version is stored; the processing pipeline picks it up.
/// Carries identifiers only, never document content or personal data.
/// </summary>
[EventName(EventName)]
public class DocumentUploadedEto
{
    public const string EventName = "Embarance.Documents.Uploaded";

    public Guid TenantId { get; set; }
    public Guid ClaimFileId { get; set; }
    public Guid ClaimDocumentId { get; set; }
    public Guid DocumentVersionId { get; set; }
    public int VersionNumber { get; set; }
    public DocumentFileType FileType { get; set; }
    public string StorageKey { get; set; } = default!;
}
