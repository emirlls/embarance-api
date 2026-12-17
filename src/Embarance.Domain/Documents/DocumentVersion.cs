using System;
using Embarance.Enums;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Embarance.Documents;

/// <summary>One immutable upload of a document. The stored object is never overwritten; a new file is a new version.</summary>
public class DocumentVersion : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ClaimDocumentId { get; private set; }
    public int VersionNumber { get; private set; }
    public string FileName { get; private set; } = default!;
    public DocumentFileType FileType { get; private set; }
    public string ContentType { get; private set; } = default!;
    public long SizeInBytes { get; private set; }
    public string Sha256 { get; private set; } = default!;
    public string StorageKey { get; private set; } = default!;
    public Guid? UploadedByUserId { get; private set; }
    public DateTime UploadedAt { get; private set; }

    protected DocumentVersion()
    {
    }

    internal DocumentVersion(Guid id, Guid? tenantId, Guid claimDocumentId, int versionNumber, InspectedFile file,
        string storageKey, Guid? uploadedByUserId, DateTime uploadedAt) : base(id)
    {
        TenantId = tenantId;
        ClaimDocumentId = claimDocumentId;
        VersionNumber = versionNumber;
        FileName = file.FileName;
        FileType = file.FileType;
        ContentType = file.ContentType;
        SizeInBytes = file.SizeInBytes;
        Sha256 = file.Sha256;
        StorageKey = storageKey;
        UploadedByUserId = uploadedByUserId;
        UploadedAt = uploadedAt;
    }
}
