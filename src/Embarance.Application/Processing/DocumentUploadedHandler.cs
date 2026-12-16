using System.Threading.Tasks;
using Embarance.Etos;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace Embarance.Processing;

/// <summary>Turns an upload (delivered through RabbitMQ, deduplicated by the inbox) into a processing job.</summary>
public class DocumentUploadedHandler : IDistributedEventHandler<DocumentUploadedEto>, ITransientDependency
{
    private readonly DocumentProcessingManager _processingManager;
    private readonly ICurrentTenant _currentTenant;

    public DocumentUploadedHandler(DocumentProcessingManager processingManager, ICurrentTenant currentTenant)
    {
        _processingManager = processingManager;
        _currentTenant = currentTenant;
    }

    [UnitOfWork]
    public virtual async Task HandleEventAsync(DocumentUploadedEto eventData)
    {
        using (_currentTenant.Change(eventData.TenantId))
        {
            await _processingManager.QueueAsync(eventData.TenantId, eventData.ClaimDocumentId, eventData.DocumentVersionId);
        }
    }
}
