using System.Threading;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Documents;
using Embarance.Enums;
using Volo.Abp.BlobStoring;
using Volo.Abp.DependencyInjection;

namespace Embarance.Processing;

/// <summary>Reads the stored file's page texts.</summary>
[ExposeServices(typeof(IDocumentProcessingStep))]
public class TextExtractionStep : IDocumentProcessingStep, ITransientDependency
{
    private readonly IDocumentTextExtractor _extractor;
    private readonly IBlobContainer<ClaimDocumentContainer> _blobContainer;
    private readonly DocumentProcessingManager _processingManager;

    public TextExtractionStep(IDocumentTextExtractor extractor, IBlobContainer<ClaimDocumentContainer> blobContainer,
        DocumentProcessingManager processingManager)
    {
        _extractor = extractor;
        _blobContainer = blobContainer;
        _processingManager = processingManager;
    }

    public ProcessingStage Stage => ProcessingStage.TextExtraction;

    public async Task<ProcessingCompletion> RunAsync(ProcessingWorkItem item, CancellationToken cancellationToken)
    {
        await using var content = await _blobContainer.GetOrNullAsync(item.StorageKey, cancellationToken)
                                  ?? throw new DocumentProcessingException(ProcessingConstants.ErrorCodes.FileUnavailable, isTransient: false);
        var result = await _extractor.ExtractAsync(item.FileName, content, cancellationToken);
        return (job, document, token) => _processingManager.CompleteTextExtractionAsync(job, document, result, token);
    }
}
