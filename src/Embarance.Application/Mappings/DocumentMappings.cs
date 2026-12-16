using System.Linq;
using Embarance.Documents;
using Embarance.Dtos.Documents;

namespace Embarance.Mappings;

public static class DocumentMappings
{
    public static ClaimDocumentDto ToDto(this ClaimDocument document) => new()
    {
        Id = document.Id,
        ClaimFileId = document.ClaimFileId,
        Category = document.Category,
        IsCategoryConfirmed = document.IsCategoryConfirmed,
        Status = document.Status,
        CurrentVersionNumber = document.CurrentVersionNumber,
        RejectionReason = document.RejectionReason,
        CreationTime = document.CreationTime,
        Versions = document.Versions.OrderByDescending(v => v.VersionNumber).Select(ToDto).ToList()
    };

    public static DocumentVersionDto ToDto(this DocumentVersion version) => new()
    {
        Id = version.Id,
        VersionNumber = version.VersionNumber,
        FileName = version.FileName,
        FileType = version.FileType,
        ContentType = version.ContentType,
        SizeInBytes = version.SizeInBytes,
        Sha256 = version.Sha256,
        UploadedByUserId = version.UploadedByUserId,
        UploadedAt = version.UploadedAt
    };
}
