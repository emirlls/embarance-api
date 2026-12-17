using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace Embarance.Findings;

/// <summary>Queues an analysis for open claims created before claim analysis existed; runs once per worker start.</summary>
public class ClaimAnalysisBackfill : ITransientDependency
{
    private const int BatchSize = 200;

    private readonly IClaimAnalysisRepository _analysisRepository;
    private readonly ClaimAnalysisManager _analysisManager;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly IDataFilter _dataFilter;

    public ILogger<ClaimAnalysisBackfill> Logger { get; set; } = NullLogger<ClaimAnalysisBackfill>.Instance;

    public ClaimAnalysisBackfill(IClaimAnalysisRepository analysisRepository, ClaimAnalysisManager analysisManager,
        IUnitOfWorkManager unitOfWorkManager, ICurrentTenant currentTenant, IDataFilter dataFilter)
    {
        _analysisRepository = analysisRepository;
        _analysisManager = analysisManager;
        _unitOfWorkManager = unitOfWorkManager;
        _currentTenant = currentTenant;
        _dataFilter = dataFilter;
    }

    public async Task<int> QueueMissingAsync(CancellationToken cancellationToken = default)
    {
        var queued = 0;
        while (true)
        {
            using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            List<(Guid TenantId, Guid ClaimFileId)> claims;
            using (_dataFilter.Disable<IMultiTenant>())
            {
                claims = await _analysisRepository.GetOpenClaimsWithoutAnalysisAsync(BatchSize, cancellationToken);
            }

            foreach (var (tenantId, claimFileId) in claims)
            {
                using (_currentTenant.Change(tenantId))
                {
                    await _analysisManager.RequestAsync(tenantId, claimFileId, cancellationToken);
                }
            }

            await unitOfWork.CompleteAsync(cancellationToken);
            queued += claims.Count;
            if (claims.Count < BatchSize)
            {
                break;
            }
        }

        if (queued > 0)
        {
            Logger.LogInformation("Queued the analysis of {Count} claims that were never analyzed.", queued);
        }

        return queued;
    }
}
