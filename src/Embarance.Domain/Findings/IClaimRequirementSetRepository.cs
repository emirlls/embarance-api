using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Findings;

public interface IClaimRequirementSetRepository : IRepository<ClaimRequirementSet, Guid>
{
    /// <summary>The tenant's own checklist; <c>null</c> while it uses the built-in one.</summary>
    Task<ClaimRequirementSet?> FindByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
