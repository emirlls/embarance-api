using System.ComponentModel.DataAnnotations;
using Embarance.Enums;
using Volo.Abp.Content;

namespace Embarance.Dtos.Documents;

public class UploadClaimDocumentDto
{
    [Required]
    public IRemoteStreamContent File { get; set; } = default!;

    /// <summary>Leave <see cref="DocumentCategory.Unknown"/> to let the processing pipeline suggest one.</summary>
    [EnumDataType(typeof(DocumentCategory))]
    public DocumentCategory Category { get; set; } = DocumentCategory.Unknown;
}

public class UploadDocumentVersionDto
{
    [Required]
    public IRemoteStreamContent File { get; set; } = default!;
}
