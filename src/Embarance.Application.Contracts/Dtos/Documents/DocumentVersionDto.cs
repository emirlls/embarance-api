using System;
using Embarance.Enums;

namespace Embarance.Dtos.Documents;

public class DocumentVersionDto
{
    public Guid Id { get; set; }
    public int VersionNumber { get; set; }
    public string FileName { get; set; } = default!;
    public DocumentFileType FileType { get; set; }
    public string ContentType { get; set; } = default!;
    public long SizeInBytes { get; set; }
    public string Sha256 { get; set; } = default!;
    public Guid? UploadedByUserId { get; set; }
    public DateTime UploadedAt { get; set; }
}
