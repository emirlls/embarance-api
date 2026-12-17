using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Documents;
using Embarance.Enums;
using Embarance.Etos;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.EventBus.Distributed;

namespace Embarance.Processing;

/// <summary>
/// Opens processing jobs and applies their outcome to the document. A version is processed in two steps: text
/// extraction, then analysis (category and fields) of the stored text. The document is finished by the analysis.
/// </summary>
public class DocumentProcessingManager : DomainService
{
    private readonly IDocumentProcessingJobRepository _jobRepository;
    private readonly IDocumentPageRepository _pageRepository;
    private readonly IDocumentAnalysisRepository _analysisRepository;
    private readonly IDistributedEventBus _distributedEventBus;

    public DocumentProcessingManager(
        IDocumentProcessingJobRepository jobRepository,
        IDocumentPageRepository pageRepository,
        IDocumentAnalysisRepository analysisRepository,
        IDistributedEventBus distributedEventBus
    )
    {
        _jobRepository = jobRepository;
        _pageRepository = pageRepository;
        _analysisRepository = analysisRepository;
        _distributedEventBus = distributedEventBus;
    }

    /// <summary>Opens the job of an uploaded version; a redelivered upload event opens nothing new.</summary>
    public async Task QueueAsync(Guid tenantId, Guid claimDocumentId, Guid documentVersionId, CancellationToken cancellationToken = default)
    {
        if (await _jobRepository.AnyForVersionAsync(documentVersionId, ProcessingStage.TextExtraction, cancellationToken))
        {
            return;
        }

        await _jobRepository.InsertAsync(
            NewJob(tenantId, claimDocumentId, documentVersionId, ProcessingStage.TextExtraction), cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Processes the current version again, unless a job for the document is still open. When only the analysis
    /// failed, the stored text is analyzed again without reading the file; otherwise both steps run.
    /// </summary>
    public async Task<DocumentProcessingJob> ReprocessAsync(ClaimDocument document, CancellationToken cancellationToken = default)
    {
        if (await _jobRepository.FindActiveByDocumentAsync(document.Id, cancellationToken) is not null)
        {
            throw new BusinessException(ExceptionCodes.Document.ProcessingInProgress);
        }

        var versionId = document.CurrentVersion!.Id;
        var latest = (await _jobRepository.GetLatestByDocumentsAsync([document.Id], cancellationToken)).GetValueOrDefault(document.Id);
        var analysisOnly = latest is { Stage: ProcessingStage.Analysis, Status: ProcessingJobStatus.Failed }
                           && latest.DocumentVersionId == versionId
                           && await _pageRepository.AnyForVersionAsync(versionId, cancellationToken);

        document.QueueForReprocessing();
        var job = NewJob(document.TenantId!.Value, document.Id, versionId,
            analysisOnly ? ProcessingStage.Analysis : ProcessingStage.TextExtraction);
        return await _jobRepository.InsertAsync(job, cancellationToken: cancellationToken);
    }

    /// <summary>Opens the analysis job of a version whose text is stored; a version that has one gets no second.</summary>
    public async Task<bool> QueueAnalysisAsync(Guid tenantId, Guid claimDocumentId, Guid documentVersionId,
        CancellationToken cancellationToken = default)
    {
        if (await _jobRepository.AnyForVersionAsync(documentVersionId, ProcessingStage.Analysis, cancellationToken))
        {
            return false;
        }

        await _jobRepository.InsertAsync(NewJob(tenantId, claimDocumentId, documentVersionId, ProcessingStage.Analysis),
            cancellationToken: cancellationToken);
        return true;
    }

    /// <summary>Replaces the version's pages with the extraction result, finishes the job and queues the analysis.</summary>
    public async Task CompleteTextExtractionAsync(DocumentProcessingJob job, ClaimDocument document, DocumentTextExtraction result,
        CancellationToken cancellationToken = default)
    {
        await _pageRepository.DeleteByVersionAsync(job.DocumentVersionId, cancellationToken);
        await _pageRepository.InsertManyAsync(
            result.Pages.Select(page => new DocumentPage(GuidGenerator.Create(), job.TenantId!.Value, document.Id,
                job.DocumentVersionId, page)),
            cancellationToken: cancellationToken);
        job.Succeed(result.EngineName, result.EngineVersion, Clock.Now);

        if (document.CurrentVersion?.Id != job.DocumentVersionId || !document.IsEditable)
        {
            return;
        }

        // A reprocessed version analyzes its new text even though it was analyzed before.
        await _jobRepository.InsertAsync(NewJob(job.TenantId!.Value, document.Id, job.DocumentVersionId, ProcessingStage.Analysis),
            cancellationToken: cancellationToken);
        await _distributedEventBus.PublishAsync(new DocumentTextExtractedEto
        {
            TenantId = job.TenantId!.Value,
            ClaimFileId = document.ClaimFileId,
            ClaimDocumentId = document.Id,
            DocumentVersionId = job.DocumentVersionId,
            PageCount = result.Pages.Count,
            NeedsReview = result.Warnings.Contains(ProcessingConstants.Warnings.NoTextFound)
                          || result.Warnings.Contains(ProcessingConstants.Warnings.LowOcrConfidence)
        });
    }

    /// <summary>
    /// Stores the checked analysis, applies a confident category, finishes the job and the document, and announces it.
    /// </summary>
    public async Task<DocumentAnalysis> CompleteAnalysisAsync(DocumentProcessingJob job, ClaimDocument document,
        IReadOnlyList<DocumentPage> pages, DocumentAnalysisResult result, DocumentCategory? confirmedCategory,
        CancellationToken cancellationToken = default)
    {
        var analysis = new DocumentAnalysis(GuidGenerator.Create(), document, job.DocumentVersionId, result, pages,
            confirmedCategory, GuidGenerator.Create);
        await _analysisRepository.InsertAsync(analysis, cancellationToken: cancellationToken);
        job.Succeed(analysis.ModelName, analysis.PromptVersion, Clock.Now);

        if (document.CurrentVersion?.Id != job.DocumentVersionId || !document.IsEditable)
        {
            return analysis;
        }

        if (!analysis.CategoryNeedsReview)
        {
            document.ApplyClassification(analysis.Category);
        }

        document.MarkProcessed(job.DocumentVersionId, analysis.NeedsReview);
        await _distributedEventBus.PublishAsync(new DocumentAnalyzedEto
        {
            TenantId = job.TenantId!.Value,
            ClaimFileId = document.ClaimFileId,
            ClaimDocumentId = document.Id,
            DocumentVersionId = job.DocumentVersionId,
            DocumentAnalysisId = analysis.Id,
            Category = analysis.Category,
            FieldCount = analysis.Fields.Count,
            NeedsReview = analysis.NeedsReview
        });
        return analysis;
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

    private DocumentProcessingJob NewJob(Guid tenantId, Guid claimDocumentId, Guid documentVersionId, ProcessingStage stage)
        => new(GuidGenerator.Create(), tenantId, claimDocumentId, documentVersionId, stage, Clock.Now);
}
