using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Documents;
using Embarance.Etos;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.EventBus.Distributed;

namespace Embarance.Processing;

/// <summary>Opens processing jobs and applies their outcome to the document.</summary>
public class DocumentProcessingManager : DomainService
{
    private readonly IDocumentProcessingJobRepository _jobRepository;
    private readonly IDocumentPageRepository _pageRepository;
    private readonly IDistributedEventBus _distributedEventBus;

    public DocumentProcessingManager(
        IDocumentProcessingJobRepository jobRepository,
        IDocumentPageRepository pageRepository,
        IDistributedEventBus distributedEventBus
    )
    {
        _jobRepository = jobRepository;
        _pageRepository = pageRepository;
        _distributedEventBus = distributedEventBus;
    }

    /// <summary>Opens the job of an uploaded version; a redelivered upload event opens nothing new.</summary>
    public async Task QueueAsync(Guid tenantId, Guid claimDocumentId, Guid documentVersionId, CancellationToken cancellationToken = default)
    {
        if (await _jobRepository.AnyForVersionAsync(documentVersionId, cancellationToken))
        {
            return;
        }

        await _jobRepository.InsertAsync(
            new DocumentProcessingJob(GuidGenerator.Create(), tenantId, claimDocumentId, documentVersionId, Clock.Now),
            cancellationToken: cancellationToken);
    }

    /// <summary>Runs extraction of the current version again, unless a job for the document is still open.</summary>
    public async Task<DocumentProcessingJob> ReprocessAsync(ClaimDocument document, CancellationToken cancellationToken = default)
    {
        if (await _jobRepository.FindActiveByDocumentAsync(document.Id, cancellationToken) is not null)
        {
            throw new BusinessException(ExceptionCodes.Document.ProcessingInProgress);
        }

        document.QueueForReprocessing();
        var job = new DocumentProcessingJob(GuidGenerator.Create(), document.TenantId!.Value, document.Id,
            document.CurrentVersion!.Id, Clock.Now);
        return await _jobRepository.InsertAsync(job, cancellationToken: cancellationToken);
    }

    /// <summary>Replaces the version's pages with the extraction result and finishes the job.</summary>
    public async Task CompleteAsync(DocumentProcessingJob job, ClaimDocument document, DocumentTextExtraction result,
        CancellationToken cancellationToken = default)
    {
        await _pageRepository.DeleteByVersionAsync(job.DocumentVersionId, cancellationToken);
        await _pageRepository.InsertManyAsync(
            result.Pages.Select(page => new DocumentPage(GuidGenerator.Create(), job.TenantId!.Value, document.Id,
                job.DocumentVersionId, page)),
            cancellationToken: cancellationToken);

        var needsReview = result.Warnings.Contains(ProcessingConstants.Warnings.NoTextFound)
                          || result.Warnings.Contains(ProcessingConstants.Warnings.LowOcrConfidence);
        job.Succeed(result.EngineName, result.EngineVersion, Clock.Now);
        document.MarkProcessed(job.DocumentVersionId, needsReview);

        if (document.CurrentVersion?.Id == job.DocumentVersionId)
        {
            await _distributedEventBus.PublishAsync(new DocumentTextExtractedEto
            {
                TenantId = job.TenantId!.Value,
                ClaimFileId = document.ClaimFileId,
                ClaimDocumentId = document.Id,
                DocumentVersionId = job.DocumentVersionId,
                PageCount = result.Pages.Count,
                NeedsReview = needsReview
            });
        }
    }

    /// <summary>Records a failed attempt: the job is retried later or the document is failed for good.</summary>
    public async Task FailAsync(DocumentProcessingJob job, ClaimDocument? document, string errorCode, bool isTransient)
    {
        if (job.Fail(errorCode, isTransient, Clock.Now))
        {
            document?.MarkProcessingRetry(job.DocumentVersionId);
            return;
        }

        await PublishFailureAsync(job, document);
    }

    /// <summary>Announces a job that ended in failure (also one that failed while being started).</summary>
    public async Task PublishFailureAsync(DocumentProcessingJob job, ClaimDocument? document)
    {
        if (document is null || document.CurrentVersion?.Id != job.DocumentVersionId)
        {
            return;
        }

        document.MarkProcessingFailed(job.DocumentVersionId);
        await _distributedEventBus.PublishAsync(new DocumentProcessingFailedEto
        {
            TenantId = job.TenantId!.Value,
            ClaimFileId = document.ClaimFileId,
            ClaimDocumentId = document.Id,
            DocumentVersionId = job.DocumentVersionId,
            ErrorCode = job.LastErrorCode!
        });
    }
}
