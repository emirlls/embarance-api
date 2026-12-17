using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Findings;

public interface IClaimAnalysisRepository : IRepository<ClaimAnalysis, Guid>
{
    Task<ClaimAnalysis?> FindByClaimAsync(Guid claimFileId, CancellationToken cancellationToken = default);

    /// <summary>Due analyses of every tenant (called with the tenant filter disabled), the longest waiting first.</summary>
    Task<List<ClaimAnalysis>> GetDueAsync(DateTime now, int maxCount, CancellationToken cancellationToken = default);

    Task<List<ClaimAnalysis>> GetByClaimsAsync(IReadOnlyCollection<Guid> claimFileIds, CancellationToken cancellationToken = default);

    /// <summary>Claims of the current tenant that are not completed or cancelled.</summary>
    Task<List<Guid>> GetOpenClaimIdsAsync(CancellationToken cancellationToken = default);

    /// <summary>Open claims that were never analyzed (created before claim analysis existed); called with the tenant filter disabled.</summary>
    Task<List<(Guid TenantId, Guid ClaimFileId)>> GetOpenClaimsWithoutAnalysisAsync(int maxCount, CancellationToken cancellationToken = default);
}
