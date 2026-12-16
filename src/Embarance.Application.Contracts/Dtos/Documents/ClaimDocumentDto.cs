using System;
using System.Collections.Generic;
using Embarance.Enums;
using Volo.Abp.Application.Dtos;

namespace Embarance.Dtos.Documents;

public class ClaimDocumentDto : EntityDto<Guid>
{
    public Guid ClaimFileId { get; set; }
    public DocumentCategory Category { get; set; }
    public bool IsCategoryConfirmed { get; set; }
    public DocumentStatus Status { get; set; }
    public int CurrentVersionNumber { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime CreationTime { get; set; }

    /// <summary>All versions, newest first.</summary>
    public List<DocumentVersionDto> Versions { get; set; } = [];
}
