using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Services;

namespace Embarance.Findings;

public class ClaimAnalysisManager : DomainService
{
    private readonly IClaimAnalysisRepository _analysisRepository;

    public ClaimAnalysisManager(IClaimAnalysisRepository analysisRepository)
    {
        _analysisRepository = analysisRepository;
    }

    /// <summary>Asks for the claim to be analyzed (again) shortly; requests that come together make one run.</summary>
    public async Task<ClaimAnalysis> RequestAsync(Guid tenantId, Guid claimFileId, CancellationToken cancellationToken = default)
    {
        var analysis = await _analysisRepository.FindByClaimAsync(claimFileId, cancellationToken);
        if (analysis is null)
        {
            return await _analysisRepository.InsertAsync(new ClaimAnalysis(GuidGenerator.Create(), tenantId, claimFileId, Clock.Now),
                cancellationToken: cancellationToken);
        }

        analysis.Request(Clock.Now);
        return await _analysisRepository.UpdateAsync(analysis, cancellationToken: cancellationToken);
    }

    /// <summary>Asks for every open claim of the tenant to be analyzed again (the checklist changed).</summary>
    public async Task RequestOpenClaimsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var claimIds = await _analysisRepository.GetOpenClaimIdsAsync(cancellationToken);
        var existing = (await _analysisRepository.GetByClaimsAsync(claimIds, cancellationToken)).ToDictionary(a => a.ClaimFileId);
        foreach (var analysis in existing.Values)
        {
            analysis.Request(Clock.Now);
        }

        await _analysisRepository.UpdateManyAsync(existing.Values, cancellationToken: cancellationToken);
        await _analysisRepository.InsertManyAsync(claimIds.Where(id => !existing.ContainsKey(id))
            .Select(id => new ClaimAnalysis(GuidGenerator.Create(), tenantId, id, Clock.Now)), cancellationToken: cancellationToken);
    }
}
