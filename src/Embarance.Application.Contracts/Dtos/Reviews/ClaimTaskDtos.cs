using System;
using System.ComponentModel.DataAnnotations;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp.Application.Dtos;

namespace Embarance.Dtos.Reviews;

public class ClaimTaskDto
{
    public Guid Id { get; set; }
    public Guid ClaimFileId { get; set; }
    public string ClaimNumber { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string? Description { get; set; }
    public Guid? AssignedUserId { get; set; }
    public DateTime? DueAt { get; set; }
    public ClaimTaskStatus Status { get; set; }
    public bool IsOverdue { get; set; }
    public Guid? ClosedByUserId { get; set; }
    public DateTime? ClosedAt { get; set; }
    public Guid? CreatorId { get; set; }
    public DateTime CreationTime { get; set; }
}

public class CreateClaimTaskDto
{
    [Required]
    [StringLength(ReviewConstants.TaskTitleMaxLength)]
    public string Title { get; set; } = default!;

    [StringLength(ReviewConstants.TaskDescriptionMaxLength)]
    public string? Description { get; set; }

    /// <summary>An active user of the tenant; <c>null</c> leaves the task unassigned.</summary>
    public Guid? AssignedUserId { get; set; }

    public DateTime? DueAt { get; set; }
}

public class UpdateClaimTaskDto : CreateClaimTaskDto;

public class GetMyTasksInput : PagedResultRequestDto
{
    /// <summary>Open tasks unless another state is asked for.</summary>
    public ClaimTaskStatus? Status { get; set; } = ClaimTaskStatus.Open;
}
