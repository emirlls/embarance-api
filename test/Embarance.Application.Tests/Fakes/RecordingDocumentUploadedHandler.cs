using System.Collections.Concurrent;
using System.Threading.Tasks;
using Embarance.Etos;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;

namespace Embarance.Fakes;

public class RecordingDocumentUploadedHandler : IDistributedEventHandler<DocumentUploadedEto>, ISingletonDependency
{
    public ConcurrentQueue<DocumentUploadedEto> Events { get; } = new();

    public Task HandleEventAsync(DocumentUploadedEto eventData)
    {
        Events.Enqueue(eventData);
        return Task.CompletedTask;
    }
}
