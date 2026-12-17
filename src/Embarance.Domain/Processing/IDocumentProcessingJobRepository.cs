using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Enums;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Processing;

public sealed record DocumentVersionReference(Guid TenantId, Guid ClaimDocumentId, Guid DocumentVersionId);

public interface IDocumentProcessingJobRepository : IRepository<DocumentProcessingJob, Guid>
{
    /// <summary>
    /// Jobs whose attempt is due (pending and past their retry time, or running past their lease), oldest first.
    /// Called with the tenant filter disabled by the worker, which serves every tenant.
    /// </summary>
    Task<List<DocumentProcessingJob>> GetDueAsync(DateTime now, int maxCount, CancellationToken cancellationToken = default);

    /// <summary>
    /// Current versions of finished, editable documents that have page texts but neither an analysis nor an analysis
    /// job: documents processed before analysis existed. Called with the tenant filter disabled.
    /// </summary>
    Task<List<DocumentVersionReference>> GetVersionsWithoutAnalysisAsync(int maxCount, CancellationToken cancellationToken = default);

    Task<bool> AnyForVersionAsync(Guid documentVersionId, ProcessingStage stage, CancellationToken cancellationToken = default);

    Task<DocumentProcessingJob?> FindActiveByDocumentAsync(Guid claimDocumentId, CancellationToken cancellationToken = default);

    /// <summary>The newest job of each given document.</summary>
    Task<Dictionary<Guid, DocumentProcessingJob>> GetLatestByDocumentsAsync(IReadOnlyCollection<Guid> claimDocumentIds,
        CancellationToken cancellationToken = default);
}
