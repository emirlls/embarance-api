using System.ComponentModel.DataAnnotations;
using Embarance.Constants;
using Embarance.Enums;

namespace Embarance.Dtos.Findings;

public class ReviewFindingDto
{
    [Required]
    public FindingReviewStatus Status { get; set; }

    /// <summary>Required when dismissing: why it needs no action.</summary>
    [StringLength(FindingConstants.ReviewNoteMaxLength)]
    public string? Note { get; set; }
}
