using System;
using Embarance.Common;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Embarance.Reviews;

/// <summary>Work to do on a claim (call the insured, ask for a document), for someone, by a date.</summary>
public class ClaimTask : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ClaimFileId { get; private set; }
    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }
    public Guid? AssignedUserId { get; private set; }
    public DateTime? DueAt { get; private set; }
    public ClaimTaskStatus Status { get; private set; }

    /// <summary>Who completed or cancelled the task, and when.</summary>
    public Guid? ClosedByUserId { get; private set; }

    public DateTime? ClosedAt { get; private set; }

    protected ClaimTask()
    {
    }

    internal ClaimTask(Guid id, Guid tenantId, Guid claimFileId, string title, string? description, DateTime? dueAt) : base(id)
    {
        TenantId = tenantId;
        ClaimFileId = claimFileId;
        Status = ClaimTaskStatus.Open;
        SetText(title, description, dueAt);
    }

    public bool IsOverdue(DateTime now) => Status == ClaimTaskStatus.Open && DueAt < now;

    public void Change(string title, string? description, DateTime? dueAt)
    {
        EnsureOpen();
        SetText(title, description, dueAt);
    }

    /// <summary>Use <see cref="ClaimReviewManager"/>: the user must be active in the task's tenant.</summary>
    internal void Assign(Guid? userId)
    {
        EnsureOpen();
        AssignedUserId = userId;
    }

    public void Complete(Guid? userId, DateTime now) => Close(ClaimTaskStatus.Completed, userId, now);

    public void Cancel(Guid? userId, DateTime now) => Close(ClaimTaskStatus.Cancelled, userId, now);

    private void Close(ClaimTaskStatus status, Guid? userId, DateTime now)
    {
        EnsureOpen();
        Status = status;
        ClosedByUserId = userId;
        ClosedAt = now;
    }

    private void SetText(string title, string? description, DateTime? dueAt)
    {
        Title = Check.Length(Check.NotNullOrWhiteSpace(title, nameof(title)).Trim(), nameof(title), ReviewConstants.TaskTitleMaxLength)!;
        Description = TextNormalizer.Optional(description, nameof(description), ReviewConstants.TaskDescriptionMaxLength);
        DueAt = TextNormalizer.Utc(dueAt);
    }

    private void EnsureOpen()
    {
        if (Status != ClaimTaskStatus.Open)
        {
            throw new BusinessException(ExceptionCodes.ClaimTask.NotOpen);
        }
    }
}
