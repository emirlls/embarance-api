using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Services;

namespace Embarance.Findings;

/// <summary>The tenant's checklist; the built-in one until the tenant saves its own.</summary>
public class ClaimRequirementManager : DomainService
{
    private readonly IClaimRequirementSetRepository _repository;

    public ClaimRequirementManager(IClaimRequirementSetRepository repository)
    {
        _repository = repository;
    }

    public async Task<(ClaimRequirementSet Set, bool IsDefault)> GetAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var set = await _repository.FindByTenantAsync(tenantId, cancellationToken);
        return set is null ? (ClaimRequirementSet.CreateDefault(Guid.Empty, tenantId), true) : (set, false);
    }

    public async Task<ClaimRequirementSet> ReplaceAsync(Guid tenantId, IReadOnlyCollection<DocumentRequirement> documents,
        CancellationToken cancellationToken = default)
    {
        var set = await _repository.FindByTenantAsync(tenantId, cancellationToken);
        if (set is null)
        {
            set = ClaimRequirementSet.CreateDefault(GuidGenerator.Create(), tenantId);
            set.Replace(documents);
            return await _repository.InsertAsync(set, cancellationToken: cancellationToken);
        }

        set.Replace(documents);
        return await _repository.UpdateAsync(set, cancellationToken: cancellationToken);
    }
}
