using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Constants;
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

    /// <summary>Pages with text, in order, up to the service's limit; the rest are left out and the result goes to review.</summary>
    private static (List<DocumentPage> Pages, bool Truncated) WithinBudget(List<DocumentPage> pages)
    {
        var sent = new List<DocumentPage>();
        var used = 0;
        foreach (var page in pages.Where(p => TextFold.HasText(p.Text)).OrderBy(p => p.PageNumber))
        {
            if (used + page.Text.Length > ProcessingConstants.MaxAnalysisCharacters)
            {
                return (sent, true);
            }

            sent.Add(page);
            used += page.Text.Length;
        }

        return (sent, false);
    }

    /// <summary>A document without readable text is not sent: it is Unknown and goes to review.</summary>
    private static DocumentAnalysisResult NothingToAnalyze() => new(
        new AnalyzedClassification(nameof(DocumentCategory.Unknown), 0, ClassificationMethod.None), [], [], "none", "none");

    public async Task<ProcessingCompletion> RunAsync(ProcessingWorkItem item, CancellationToken cancellationToken)
    {
        List<DocumentPage> pages;
        using (var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false))
        {
            pages = await _pageRepository.GetListByVersionAsync(item.DocumentVersionId, cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);
        }

        var (sent, truncated) = WithinBudget(pages);
        var result = sent.Count == 0
            ? NothingToAnalyze()
            : await _analyzer.AnalyzeAsync(
                new DocumentAnalysisInput(sent, DocumentFieldSchemas.ByCategory, item.ConfirmedCategory), cancellationToken);
        if (truncated)
        {
            result = result with { Warnings = [.. result.Warnings, ProcessingConstants.Warnings.TextTruncatedForModel] };
        }

        return async (job, document, token) =>
            await _processingManager.CompleteAnalysisAsync(job, document, pages, result, item.ConfirmedCategory, token);
    }
}
