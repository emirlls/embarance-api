using System;
using System.Threading.Tasks;
using Embarance.Etos;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace Embarance.Findings;

/// <summary>
/// Asks for a claim analysis whenever something it depends on changed. Each event is handled in its own transaction (through
/// the inbox), so a clash with a running analysis is retried instead of failing the user's request.
/// </summary>
public class ClaimAnalysisRequestHandler :
    IDistributedEventHandler<DocumentAnalyzedEto>,
    IDistributedEventHandler<DocumentProcessingFailedEto>,
    IDistributedEventHandler<ClaimChangedEto>,
    IDistributedEventHandler<ClaimRequirementsChangedEto>,
    ITransientDependency
{
    private readonly ClaimAnalysisManager _analysisManager;
    private readonly ICurrentTenant _currentTenant;

    public ClaimAnalysisRequestHandler(ClaimAnalysisManager analysisManager, ICurrentTenant currentTenant)
    {
        _analysisManager = analysisManager;
        _currentTenant = currentTenant;
    }

    [UnitOfWork]
    public virtual Task HandleEventAsync(DocumentAnalyzedEto eventData) => RequestAsync(eventData.TenantId, eventData.ClaimFileId);

    [UnitOfWork]
    public virtual Task HandleEventAsync(DocumentProcessingFailedEto eventData) => RequestAsync(eventData.TenantId, eventData.ClaimFileId);

    [UnitOfWork]
    public virtual Task HandleEventAsync(ClaimChangedEto eventData) => RequestAsync(eventData.TenantId, eventData.ClaimFileId);

    [UnitOfWork]
    public virtual async Task HandleEventAsync(ClaimRequirementsChangedEto eventData)
    {
        using (_currentTenant.Change(eventData.TenantId))
        {
            await _analysisManager.RequestOpenClaimsAsync(eventData.TenantId);
        }
    }

    private async Task RequestAsync(Guid tenantId, Guid claimFileId)
    {
        using (_currentTenant.Change(tenantId))
        {
            await _analysisManager.RequestAsync(tenantId, claimFileId);
        }
    }
}
