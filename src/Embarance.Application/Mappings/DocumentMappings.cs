using System.Linq;
using Embarance.Documents;
using Embarance.Dtos.Documents;
using Embarance.Enums;
using Embarance.Processing;

namespace Embarance.Mappings;

public static class DocumentMappings
{
    public static ClaimDocumentDto ToDto(this ClaimDocument document, DocumentProcessingJob? latestJob = null) => new()
    {
        Id = document.Id,
        ClaimFileId = document.ClaimFileId,
        Category = document.Category,
        IsCategoryConfirmed = document.IsCategoryConfirmed,
        Status = document.Status,
        CurrentVersionNumber = document.CurrentVersionNumber,
        RejectionReason = document.RejectionReason,
        CreationTime = document.CreationTime,
        Processing = latestJob is null ? null : latestJob.ToDto(document),
        Versions = document.Versions.OrderByDescending(v => v.VersionNumber).Select(ToDto).ToList()
    };

    public static DocumentProcessingDto ToDto(this DocumentProcessingJob job, ClaimDocument document) => new()
    {
        VersionNumber = document.Versions.FirstOrDefault(v => v.Id == job.DocumentVersionId)?.VersionNumber ?? 0,
        Stage = job.Stage,
        Status = job.Status,
        AttemptCount = job.AttemptCount,
        NextAttemptAt = job.Status == ProcessingJobStatus.Pending ? job.NextAttemptAt : null,
        StartedAt = job.StartedAt,
        CompletedAt = job.CompletedAt,
        LastErrorCode = job.LastErrorCode
    };

    public static DocumentPageDto ToDto(this DocumentPage page, bool canViewSensitiveData) => new()
    {
        PageNumber = page.PageNumber,
        Method = page.Method,
        Text = canViewSensitiveData ? page.Text : SensitiveText.MaskNationalIds(page.Text),
        OcrConfidence = page.OcrConfidence,
        Blocks = page.Blocks.Select(b => new DocumentTextBlockDto
        {
            Text = canViewSensitiveData ? b.Text : SensitiveText.MaskNationalIds(b.Text), X = b.X, Y = b.Y, Width = b.Width, Height = b.Height, Confidence = b.Confidence
        }).ToList()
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
