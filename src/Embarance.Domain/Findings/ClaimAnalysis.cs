using System;
using System.Collections.Generic;
using System.Linq;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Embarance.Findings;

/// <summary>
/// The claim-level analysis of one claim: when it is due, its run, and the incident summary the last run wrote.
/// Changes that come together (uploads, corrections) are analyzed once, <see cref="FindingConstants.AnalysisDelay"/>
/// after the last one; a change during a run runs it again. Findings are separate (<see cref="ClaimFinding"/>).
/// </summary>
public class ClaimAnalysis : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ClaimFileId { get; private set; }
    public ClaimAnalysisStatus Status { get; private set; }
    public DateTime RequestedAt { get; private set; }
    public DateTime DueAt { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTime? StartedAt { get; private set; }

    /// <summary>Identifies the current run, so a worker whose lease was taken over cannot write over the newer run.</summary>
    public Guid? RunId { get; private set; }
    public DateTime? LeaseExpiresAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? LastErrorCode { get; private set; }
    public List<SummaryStatement> Summary { get; private set; } = [];
    public string? SummaryModel { get; private set; }
    public string? SummaryPromptVersion { get; private set; }

    /// <summary>Why the summary is the rule-based one (the model was unavailable, or none of its sentences held).</summary>
    public string? SummaryWarning { get; private set; }

    protected ClaimAnalysis()
    {
    }

    internal ClaimAnalysis(Guid id, Guid tenantId, Guid claimFileId, DateTime now) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        ClaimFileId = Check.NotDefaultOrNull<Guid>(claimFileId, nameof(claimFileId));
        Request(now);
    }

    public bool IsDue(DateTime now) => Status switch
    {
        ClaimAnalysisStatus.Pending => DueAt <= now,
        ClaimAnalysisStatus.Running => LeaseExpiresAt <= now,
        _ => false
    };

    /// <summary>Whether the run still holds the analysis (its lease was not taken over).</summary>
    public bool IsCurrentRun(Guid runId) => Status == ClaimAnalysisStatus.Running && RunId == runId;

    public void Request(DateTime now)
    {
        RequestedAt = now;
        if (Status != ClaimAnalysisStatus.Running)
        {
            Status = ClaimAnalysisStatus.Pending;
            DueAt = now + FindingConstants.AnalysisDelay;
            AttemptCount = 0;
        }
    }

    /// <returns><c>false</c> when it is not due, or when its worker died during its last allowed attempt (it is then failed).</returns>
    public bool Start(DateTime now)
    {
        if (!IsDue(now))
        {
            return false;
        }

        if (AttemptCount >= FindingConstants.MaxAnalysisAttempts)
        {
            Finish(ClaimAnalysisStatus.Failed, ProcessingConstants.ErrorCodes.Interrupted, now);
            return false;
        }

        Status = ClaimAnalysisStatus.Running;
        AttemptCount++;
        StartedAt = now;
        RunId = Guid.NewGuid();
        LeaseExpiresAt = now + FindingConstants.AnalysisLease;
        return true;
    }

    public void Complete(IEnumerable<SummaryStatement> summary, string model, string promptVersion, string? warning, DateTime now)
    {
        EnsureRunning();
        Summary = summary.ToList();
        SummaryModel = Truncate(model, ProcessingConstants.ModelNameMaxLength);
        SummaryPromptVersion = Truncate(promptVersion, ProcessingConstants.PromptVersionMaxLength);
        SummaryWarning = warning is null ? null : Truncate(warning, FindingConstants.SummaryWarningMaxLength);
        Finish(ClaimAnalysisStatus.Completed, null, now);
    }

    public void Fail(string errorCode, DateTime now)
    {
        EnsureRunning();
        if (AttemptCount < FindingConstants.MaxAnalysisAttempts)
        {
            Status = ClaimAnalysisStatus.Pending;
            LastErrorCode = Truncate(errorCode, ProcessingConstants.ErrorCodeMaxLength);
            LeaseExpiresAt = null;
            DueAt = now + FindingConstants.RetryBaseDelay * Math.Pow(2, AttemptCount - 1);
            return;
        }

        Finish(ClaimAnalysisStatus.Failed, errorCode, now);
    }

    private void Finish(ClaimAnalysisStatus status, string? errorCode, DateTime now)
    {
        LastErrorCode = errorCode is null ? null : Truncate(errorCode, ProcessingConstants.ErrorCodeMaxLength);
        LeaseExpiresAt = null;
        CompletedAt = now;
        Status = status;
        if (StartedAt is not null && RequestedAt > StartedAt)
        {
            // The claim changed while it ran: this result is already old.
            Status = ClaimAnalysisStatus.Pending;
            DueAt = RequestedAt + FindingConstants.AnalysisDelay;
            AttemptCount = 0;
        }
    }

    private void EnsureRunning()
    {
        if (Status != ClaimAnalysisStatus.Running)
        {
            throw new InvalidOperationException($"Claim analysis {Id} is {Status}, not running.");
        }
    }

    private static string Truncate(string value, int maxLength) => value.Length <= maxLength ? value : value[..maxLength];
}

/// <summary>A sentence of the incident summary as a model (or the fallback) wrote it, citing <see cref="ClaimFact.Id"/>s.</summary>
public sealed record SummarySentence(string Text, IReadOnlyList<string> FactIds);

/// <summary>A stored summary sentence with the places that state its facts; none means it is not verified by the documents.</summary>
public sealed record SummaryStatement(string Text, IReadOnlyList<FindingEvidence> Sources);
