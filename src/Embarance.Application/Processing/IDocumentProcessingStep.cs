using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Documents;
using Embarance.Enums;

namespace Embarance.Processing;

/// <summary>
/// The work of one <see cref="ProcessingStage"/>. <see cref="RunAsync"/> does the slow part (a call to the processing
/// service) outside any transaction and returns how to store its outcome; the runner applies that in one transaction.
/// </summary>
public interface IDocumentProcessingStep
{
    ProcessingStage Stage { get; }

    /// <exception cref="DocumentProcessingException">The step failed; tells whether retrying can help.</exception>
    Task<ProcessingCompletion> RunAsync(ProcessingWorkItem item, CancellationToken cancellationToken);
}

/// <summary>What a started job works on, read when it was started.</summary>
public sealed record ProcessingWorkItem(
    Guid JobId,
    Guid ClaimDocumentId,
    Guid DocumentVersionId,
    string StorageKey,
    string FileName,
    DocumentCategory? ConfirmedCategory);

/// <summary>Stores a step's outcome on the job and the document (inside the finishing transaction).</summary>
public delegate Task ProcessingCompletion(DocumentProcessingJob job, ClaimDocument document, CancellationToken cancellationToken);
