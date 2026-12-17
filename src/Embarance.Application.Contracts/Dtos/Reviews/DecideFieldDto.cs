using System.ComponentModel.DataAnnotations;
using Embarance.Constants;
using Embarance.Enums;

namespace Embarance.Dtos.Reviews;

public class DecideFieldDto
{
    [Required]
    [StringLength(ProcessingConstants.FieldKeyMaxLength)]
    public string FieldKey { get; set; } = default!;

    [Required]
    public FieldDecisionKind Kind { get; set; }

    /// <summary>The right value; required when correcting, ignored otherwise.</summary>
    [StringLength(ProcessingConstants.FieldValueMaxLength)]
    public string? Value { get; set; }

    /// <summary>Required when rejecting: why the document gives no such value.</summary>
    [StringLength(ReviewConstants.DecisionNoteMaxLength)]
    public string? Note { get; set; }
}
