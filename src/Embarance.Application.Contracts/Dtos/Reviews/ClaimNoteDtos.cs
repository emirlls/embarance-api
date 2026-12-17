using System;
using System.ComponentModel.DataAnnotations;
using Embarance.Constants;

namespace Embarance.Dtos.Reviews;

public class ClaimNoteDto
{
    public Guid Id { get; set; }
    public Guid ClaimFileId { get; set; }
    public string Text { get; set; } = default!;
    public Guid? CreatorId { get; set; }
    public DateTime CreationTime { get; set; }
}

public class CreateClaimNoteDto
{
    [Required]
    [StringLength(ReviewConstants.NoteTextMaxLength)]
    public string Text { get; set; } = default!;
}
