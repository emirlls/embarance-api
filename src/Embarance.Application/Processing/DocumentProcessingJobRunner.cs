using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Documents;
using Embarance.Enums;
using Embarance.Observability;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;

namespace Embarance.Processing;

/// <summary>
/// Runs due processing jobs of every tenant. Each job runs in its tenant, in three steps: start it (one transaction,
/// so the document shows "processing"), run its stage's work (no transaction is held during the slow call), then store
/// the outcome (one transaction). Document content and extracted text are never logged.
/// </summary>
public class DocumentProcessingJobRunner : ITransientDependency
{
    private readonly IDocumentProcessingJobRepository _jobRepository;
    private readonly IClaimDocumentRepository _documentRepository;
    private readonly DocumentProcessingManager _processingManager;
    private readonly IReadOnlyDictionary<ProcessingStage, IDocumentProcessingStep> _steps;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly IDataFilter _dataFilter;
    private readonly IClock _clock;
    private readonly DocumentProcessingOptions _options;
    private readonly PipelineMetrics _metrics;
    private readonly ICorrelationIdProvider _correlationIdProvider;

    public ILogger<DocumentProcessingJobRunner> Logger { get; set; } = NullLogger<DocumentProcessingJobRunner>.Instance;

    public DocumentProcessingJobRunner(
        IDocumentProcessingJobRepository jobRepository,
        IClaimDocumentRepository documentRepository,
        DocumentProcessingManager processingManager,
        IEnumerable<IDocumentProcessingStep> steps,
        IUnitOfWorkManager unitOfWorkManager,
        ICurrentTenant currentTenant,
        IDataFilter dataFilter,
        IClock clock,
        IOptions<DocumentProcessingOptions> options,
        PipelineMetrics metrics,
        ICorrelationIdProvider correlationIdProvider
    )
    {
        _jobRepository = jobRepository;
        _documentRepository = documentRepository;
        _processingManager = processingManager;
        _steps = steps.ToDictionary(step => step.Stage);
        _unitOfWorkManager = unitOfWorkManager;
        _currentTenant = currentTenant;
        _dataFilter = dataFilter;
        _clock = clock;
        _options = options.Value;
        _metrics = metrics;
        _correlationIdProvider = correlationIdProvider;
    }

    /// <returns>The number of jobs that were attempted.</returns>
    public async Task<int> RunDueJobsAsync(CancellationToken cancellationToken = default)
    {
        var attempted = 0;
        foreach (var (jobId, tenantId) in await GetDueJobsAsync(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            using (_currentTenant.Change(tenantId))
            {
                if (await RunAsync(jobId, cancellationToken))
                {
                    attempted++;
                }
            }
        }

        return attempted;
    }

    private async Task<List<(Guid JobId, Guid? TenantId)>> GetDueJobsAsync(CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var jobs = await _jobRepository.GetDueAsync(_clock.Now, _options.BatchSize, cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);
            return jobs.Select(job => (job.Id, job.TenantId)).ToList();
        }
    }

    private async Task<bool> RunAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var started = await StartAsync(jobId, cancellationToken);
        if (started is null)
        {
            return false;
        }

        var (item, stage, waited) = started.Value;
        // Every stage of a document version runs under the version's id: its calls and logs read as one chain.
        var correlationId = item.DocumentVersionId.ToString("N");
        using var correlation = _correlationIdProvider.Change(correlationId);
        using var scope = Logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = correlationId,
            ["TenantId"] = _currentTenant.Id,
            ["DocumentId"] = item.ClaimDocumentId,
            ["ProcessingJobId"] = jobId
        });
        _metrics.StageWaited(stage, waited);
        ProcessingCompletion? completion = null;
        string? errorCode = null;
        var isTransient = false;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            completion = await _steps[stage].RunAsync(item, cancellationToken);
        }
        catch (DocumentProcessingException exception)
        {
            (errorCode, isTransient) = (exception.ErrorCode, exception.IsTransient);
            Logger.LogWarning("{Stage} of job {JobId} failed: {ErrorCode} (transient: {IsTransient})",
                stage, jobId, errorCode, isTransient);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            (errorCode, isTransient) = (ProcessingConstants.ErrorCodes.Unexpected, true);
            Logger.LogError(exception, "{Stage} of job {JobId} failed unexpectedly.", stage, jobId);
        }

        _metrics.StageRan(stage, stopwatch.Elapsed, succeeded: completion is not null);
        if (errorCode is not null)
        {
            _metrics.StageFailed(stage, errorCode, isTransient);
        }

        try
        {
            await FinishAsync(jobId, completion, errorCode, isTransient, cancellationToken);
        }
        catch (Exception exception) when (completion is not null
                                          && exception is not OperationCanceledException and not AbpDbConcurrencyException)
        {
            // The result could not be stored (its transaction is rolled back): fail the job instead of leaving it
            // running until its lease ends, and go on with the batch.
            Logger.LogError(exception, "Storing the {Stage} result of job {JobId} failed.", stage, jobId);
            await FinishAsync(jobId, completion: null, ProcessingConstants.ErrorCodes.Unexpected, isTransient: false, cancellationToken);
        }

        return true;
    }

    /// <returns>What the job works on, or <c>null</c> when there is nothing to run.</returns>
    private async Task<(ProcessingWorkItem Item, ProcessingStage Stage, TimeSpan Waited)?> StartAsync(Guid jobId, CancellationToken cancellationToken)
    {
        try
        {
            using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            var job = await _jobRepository.GetAsync(jobId, cancellationToken: cancellationToken);
            var document = await _documentRepository.FindAsync(job.ClaimDocumentId, includeDetails: true, cancellationToken);
            var now = _clock.Now;

            (ProcessingWorkItem, ProcessingStage, TimeSpan)? work = null;
            var dueAt = job.Status == ProcessingJobStatus.Running ? job.LeaseExpiresAt ?? now : job.NextAttemptAt;
            if (!job.Start(now))
            {
                // Not due any more (another worker took it), or it was interrupted on its last attempt.
                if (job.Status == Enums.ProcessingJobStatus.Failed)
                {
                    await _processingManager.PublishFailureAsync(job, document);
                }
            }
            else if (document?.IsEditable != true || document.CurrentVersion?.Id != job.DocumentVersionId)
            {
                await _processingManager.FailAsync(job, document, ProcessingConstants.ErrorCodes.Superseded, isTransient: false);
            }
            else
            {
                document.MarkProcessing(job.DocumentVersionId);
                var version = document.CurrentVersion;
                work = (new ProcessingWorkItem(job.Id, document.Id, version.Id, version.StorageKey, version.FileName,
                    document.IsCategoryConfirmed ? document.Category : null), job.Stage, now - dueAt);
            }

            await _jobRepository.UpdateAsync(job, cancellationToken: cancellationToken);
            if (document is not null)
            {
                await _documentRepository.UpdateAsync(document, cancellationToken: cancellationToken);
            }

            await unitOfWork.CompleteAsync(cancellationToken);
            return work;
        }
        catch (AbpDbConcurrencyException)
        {
            // Another worker started the job (or changed the document) at the same moment: it is theirs.
            return null;
        }
    }

    private async Task FinishAsync(Guid jobId, ProcessingCompletion? completion, string? errorCode, bool isTransient,
        CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        var job = await _jobRepository.GetAsync(jobId, cancellationToken: cancellationToken);
        var document = await _documentRepository.FindAsync(job.ClaimDocumentId, includeDetails: true, cancellationToken);

        if (completion is not null && document is not null)
        {
            await completion(job, document, cancellationToken);
        }
        else
        {
            await _processingManager.FailAsync(job, document,
                errorCode ?? ProcessingConstants.ErrorCodes.Superseded, isTransient && document is not null);
        }

        await _jobRepository.UpdateAsync(job, cancellationToken: cancellationToken);
        if (document is not null)
        {
            await _documentRepository.UpdateAsync(document, cancellationToken: cancellationToken);
        }

        await unitOfWork.CompleteAsync(cancellationToken);
    }
}
