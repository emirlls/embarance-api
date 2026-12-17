using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Enums;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace Embarance.Processing;

/// <summary>Classifies the version from its stored page texts and extracts the fields of its category.</summary>
[ExposeServices(typeof(IDocumentProcessingStep))]
public class AnalysisStep : IDocumentProcessingStep, ITransientDependency
{
    private readonly IDocumentAnalyzer _analyzer;
    private readonly IDocumentPageRepository _pageRepository;
    private readonly DocumentProcessingManager _processingManager;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public AnalysisStep(IDocumentAnalyzer analyzer, IDocumentPageRepository pageRepository,
        DocumentProcessingManager processingManager, IUnitOfWorkManager unitOfWorkManager)
    {
        _analyzer = analyzer;
        _pageRepository = pageRepository;
        _processingManager = processingManager;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public ProcessingStage Stage => ProcessingStage.Analysis;

    public async Task<ProcessingCompletion> RunAsync(ProcessingWorkItem item, CancellationToken cancellationToken)
    {
        List<DocumentPage> pages;
        using (var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false))
        {
            pages = await _pageRepository.GetListByVersionAsync(item.DocumentVersionId, cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);
        }

        var result = await _analyzer.AnalyzeAsync(
            new DocumentAnalysisInput(pages, DocumentFieldSchemas.ByCategory, item.ConfirmedCategory), cancellationToken);
        return async (job, document, token) =>
            await _processingManager.CompleteAnalysisAsync(job, document, pages, result, item.ConfirmedCategory, token);
    }
}
