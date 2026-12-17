using System.Collections.Concurrent;
using System.Threading.Tasks;
using Embarance.Etos;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;

namespace Embarance.Fakes;

public class RecordingProcessingEventsHandler :
    IDistributedEventHandler<DocumentTextExtractedEto>,
    IDistributedEventHandler<DocumentProcessingFailedEto>,
    ISingletonDependency
{
    public ConcurrentQueue<DocumentTextExtractedEto> Extracted { get; } = new();
    public ConcurrentQueue<DocumentProcessingFailedEto> Failed { get; } = new();

    public Task HandleEventAsync(DocumentTextExtractedEto eventData)
    {
        Extracted.Enqueue(eventData);
        return Task.CompletedTask;
    }

    public Task HandleEventAsync(DocumentProcessingFailedEto eventData)
    {
        Failed.Enqueue(eventData);
        return Task.CompletedTask;
    }
}
