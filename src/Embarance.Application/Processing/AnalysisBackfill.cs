using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace Embarance.Processing;

/// <summary>
/// Queues the analysis of documents whose text was extracted before analysis existed, for every tenant. Safe to run
/// again: a version that has an analysis or an analysis job is skipped.
/// </summary>
public class AnalysisBackfill : ITransientDependency
{
    private const int BatchSize = 100;

    private readonly IDocumentProcessingJobRepository _jobRepository;
    private readonly DocumentProcessingManager _processingManager;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly IDataFilter _dataFilter;

    public ILogger<AnalysisBackfill> Logger { get; set; } = NullLogger<AnalysisBackfill>.Instance;

    public AnalysisBackfill(IDocumentProcessingJobRepository jobRepository, DocumentProcessingManager processingManager,
        IUnitOfWorkManager unitOfWorkManager, ICurrentTenant currentTenant, IDataFilter dataFilter)
    {
        _jobRepository = jobRepository;
        _processingManager = processingManager;
        _unitOfWorkManager = unitOfWorkManager;
        _currentTenant = currentTenant;
        _dataFilter = dataFilter;
    }

    /// <returns>The number of analysis jobs queued.</returns>
    public async Task<int> QueueMissingAsync(CancellationToken cancellationToken = default)
    {
        var queued = 0;
        while (true)
        {
            List<DocumentVersionReference> versions;
            using (var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false))
            using (_dataFilter.Disable<IMultiTenant>())
            {
                versions = await _jobRepository.GetVersionsWithoutAnalysisAsync(BatchSize, cancellationToken);
                await unitOfWork.CompleteAsync(cancellationToken);
            }

            if (versions.Count == 0)
            {
                break;
            }

            foreach (var version in versions)
            {
                using (_currentTenant.Change(version.TenantId))
                using (var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true))
                {
                    if (await _processingManager.QueueAnalysisAsync(version.TenantId, version.ClaimDocumentId,
                            version.DocumentVersionId, cancellationToken))
                    {
                        queued++;
                    }

                    await unitOfWork.CompleteAsync(cancellationToken);
                }
            }
        }

        if (queued > 0)
        {
            Logger.LogInformation("Queued the analysis of {Count} documents processed before analysis existed.", queued);
        }

        return queued;
    }
}
