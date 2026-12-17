using System;
using Embarance.Enums;

namespace Embarance.Dtos.Documents;

/// <summary>The latest text-extraction job of a document.</summary>
public class DocumentProcessingDto
{
    public int VersionNumber { get; set; }
    public ProcessingJobStatus Status { get; set; }
    public int AttemptCount { get; set; }

    /// <summary>When a pending job is tried (again).</summary>
    public DateTime? NextAttemptAt { get; set; }

    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    /// <summary>The last failure, e.g. <c>CorruptFile</c> or <c>Timeout</c>.</summary>
    public string? LastErrorCode { get; set; }
}
