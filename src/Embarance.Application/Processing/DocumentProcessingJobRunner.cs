using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Documents;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp.BlobStoring;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Embarance.Processing;

/// <summary>
/// Runs due processing jobs of every tenant. Each job runs in its tenant, in three steps: start it (one transaction,
/// so the document shows "processing"), extract the text (no transaction is held during the slow call), then store
/// the outcome (one transaction). Document content and extracted text are never logged.
/// </summary>
public class DocumentProcessingJobRunner : ITransientDependency
{
    private readonly IDocumentProcessingJobRepository _jobRepository;
    private readonly IClaimDocumentRepository _documentRepository;
    private readonly DocumentProcessingManager _processingManager;
    private readonly IDocumentTextExtractor _extractor;
    private readonly IBlobContainer<ClaimDocumentContainer> _blobContainer;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly IDataFilter _dataFilter;
    private readonly IClock _clock;
    private readonly DocumentProcessingOptions _options;

    public ILogger<DocumentProcessingJobRunner> Logger { get; set; } = NullLogger<DocumentProcessingJobRunner>.Instance;

    public DocumentProcessingJobRunner(
        IDocumentProcessingJobRepository jobRepository,
        IClaimDocumentRepository documentRepository,
        DocumentProcessingManager processingManager,
        IDocumentTextExtractor extractor,
        IBlobContainer<ClaimDocumentContainer> blobContainer,
        IUnitOfWorkManager unitOfWorkManager,
        ICurrentTenant currentTenant,
        IDataFilter dataFilter,
        IClock clock,
        IOptions<DocumentProcessingOptions> options
    )
    {
        _jobRepository = jobRepository;
        _documentRepository = documentRepository;
        _processingManager = processingManager;
        _extractor = extractor;
        _blobContainer = blobContainer;
        _unitOfWorkManager = unitOfWorkManager;
        _currentTenant = currentTenant;
        _dataFilter = dataFilter;
        _clock = clock;
        _options = options.Value;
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

        DocumentTextExtraction? result = null;
        string? errorCode = null;
        var isTransient = false;
        try
        {
            await using var content = await _blobContainer.GetOrNullAsync(started.Value.StorageKey, cancellationToken);
            if (content is null)
            {
                (errorCode, isTransient) = (ProcessingConstants.ErrorCodes.FileUnavailable, false);
                Logger.LogError("The stored file of job {JobId} is missing.", jobId);
            }
            else
            {
                result = await _extractor.ExtractAsync(started.Value.FileName, content, cancellationToken);
            }
        }
        catch (DocumentExtractionException exception)
        {
            (errorCode, isTransient) = (exception.ErrorCode, exception.IsTransient);
            Logger.LogWarning("Text extraction of job {JobId} failed: {ErrorCode} (transient: {IsTransient})",
                jobId, errorCode, isTransient);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            (errorCode, isTransient) = (ProcessingConstants.ErrorCodes.Unexpected, true);
            Logger.LogError(exception, "Text extraction of job {JobId} failed unexpectedly.", jobId);
        }

        await FinishAsync(jobId, result, errorCode, isTransient, cancellationToken);
        return true;
    }

    /// <returns>The stored file to read, or <c>null</c> when there is nothing to run.</returns>
    private async Task<(string StorageKey, string FileName)?> StartAsync(Guid jobId, CancellationToken cancellationToken)
    {
        try
        {
            using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            var job = await _jobRepository.GetAsync(jobId, cancellationToken: cancellationToken);
            var document = await _documentRepository.FindAsync(job.ClaimDocumentId, includeDetails: true, cancellationToken);
            var now = _clock.Now;

            (string, string)? file = null;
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
                file = (document.CurrentVersion.StorageKey, document.CurrentVersion.FileName);
            }

            await _jobRepository.UpdateAsync(job, cancellationToken: cancellationToken);
            if (document is not null)
            {
                await _documentRepository.UpdateAsync(document, cancellationToken: cancellationToken);
            }

            await unitOfWork.CompleteAsync(cancellationToken);
            return file;
        }
        catch (AbpDbConcurrencyException)
        {
            // Another worker started the job (or changed the document) at the same moment: it is theirs.
            return null;
        }
    }

    private async Task FinishAsync(Guid jobId, DocumentTextExtraction? result, string? errorCode, bool isTransient,
        CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        var job = await _jobRepository.GetAsync(jobId, cancellationToken: cancellationToken);
        var document = await _documentRepository.FindAsync(job.ClaimDocumentId, includeDetails: true, cancellationToken);

        if (result is not null && document is not null)
        {
            await _processingManager.CompleteAsync(job, document, result, cancellationToken);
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
