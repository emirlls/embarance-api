using System.ComponentModel.DataAnnotations;
using Embarance.Constants;
using Embarance.Enums;

namespace Embarance.Dtos.Documents;

public class ChangeDocumentCategoryDto
{
    [EnumDataType(typeof(DocumentCategory))]
    public DocumentCategory Category { get; set; }
}

public class RejectDocumentDto
{
    [Required]
    [StringLength(DocumentConstants.RejectionReasonMaxLength)]
    public string Reason { get; set; } = default!;
}
