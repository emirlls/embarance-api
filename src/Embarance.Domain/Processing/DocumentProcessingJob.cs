using System;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Embarance.Processing;

/// <summary>
/// One processing step (<see cref="ProcessingStage"/>) of a document version, with its attempts. Transient failures (the processing
/// service is down or slow) are retried with a growing delay; permanent ones (a corrupt file) are not. A running job
/// holds a lease, so a job whose worker died is picked up again.
/// </summary>
public class DocumentProcessingJob : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ClaimDocumentId { get; private set; }
    public Guid DocumentVersionId { get; private set; }
    public ProcessingStage Stage { get; private set; }
    public ProcessingJobStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTime NextAttemptAt { get; private set; }
    public DateTime? LeaseExpiresAt { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? LastErrorCode { get; private set; }
    public string? EngineName { get; private set; }
    public string? EngineVersion { get; private set; }

    protected DocumentProcessingJob()
    {
    }

    internal DocumentProcessingJob(Guid id, Guid tenantId, Guid claimDocumentId, Guid documentVersionId,
        ProcessingStage stage, DateTime now) : base(id)
    {
        Stage = stage;
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        ClaimDocumentId = Check.NotDefaultOrNull<Guid>(claimDocumentId, nameof(claimDocumentId));
        DocumentVersionId = Check.NotDefaultOrNull<Guid>(documentVersionId, nameof(documentVersionId));
        Status = ProcessingJobStatus.Pending;
        NextAttemptAt = now;
    }

    public bool IsActive => Status is ProcessingJobStatus.Pending or ProcessingJobStatus.Running;

    public bool IsDue(DateTime now) => Status switch
    {
        ProcessingJobStatus.Pending => NextAttemptAt <= now,
        ProcessingJobStatus.Running => LeaseExpiresAt <= now,
        _ => false
    };

    /// <returns>
    /// <c>false</c> when the job is not due, or when its worker died during the last allowed attempt: the job is then
    /// failed instead of started.
    /// </returns>
    public bool Start(DateTime now)
    {
        if (!IsDue(now))
        {
            return false;
        }

        if (AttemptCount >= ProcessingConstants.MaxAttemptsFor(Stage))
        {
            Finish(ProcessingJobStatus.Failed, ProcessingConstants.ErrorCodes.Interrupted, now);
            return false;
        }

        Status = ProcessingJobStatus.Running;
        AttemptCount++;
        StartedAt = now;
        LeaseExpiresAt = now + ProcessingConstants.Lease;
        return true;
    }

    public void Succeed(string engineName, string engineVersion, DateTime now)
    {
        EnsureRunning();
        EngineName = Truncate(engineName, ProcessingConstants.EngineNameMaxLength);
        EngineVersion = Truncate(engineVersion, ProcessingConstants.EngineVersionMaxLength);
        Finish(ProcessingJobStatus.Succeeded, errorCode: null, now);
    }

    /// <returns><c>true</c> when the job will be tried again.</returns>
    public bool Fail(string errorCode, bool isTransient, DateTime now)
    {
        EnsureRunning();
        if (isTransient && AttemptCount < ProcessingConstants.MaxAttemptsFor(Stage))
        {
            Status = ProcessingJobStatus.Pending;
            LastErrorCode = Truncate(errorCode, ProcessingConstants.ErrorCodeMaxLength);
            LeaseExpiresAt = null;
            NextAttemptAt = now + ProcessingConstants.RetryBaseDelay * Math.Pow(2, AttemptCount - 1);
            return true;
        }

        Finish(ProcessingJobStatus.Failed, errorCode, now);
        return false;
    }

    private void Finish(ProcessingJobStatus status, string? errorCode, DateTime now)
    {
        Status = status;
        LastErrorCode = errorCode is null ? null : Truncate(errorCode, ProcessingConstants.ErrorCodeMaxLength);
        LeaseExpiresAt = null;
        CompletedAt = now;
    }

    private void EnsureRunning()
    {
        if (Status != ProcessingJobStatus.Running)
        {
            throw new InvalidOperationException($"Job {Id} is {Status}, not running.");
        }
    }

    private static string Truncate(string value, int maxLength) => value.Length <= maxLength ? value : value[..maxLength];
}
