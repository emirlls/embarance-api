using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Findings;
using Embarance.Findings;
using Embarance.Permissions.Claims;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.MultiTenancy;

namespace Embarance.Services.Findings;

[Authorize(ClaimPermissions.Default)]
public class ClaimRequirementAppService : EmbaranceAppService, IClaimRequirementAppService
{
    private readonly ClaimRequirementManager _requirementManager;
    private readonly ClaimAnalysisManager _analysisManager;

    public ClaimRequirementAppService(ClaimRequirementManager requirementManager, ClaimAnalysisManager analysisManager)
    {
        _requirementManager = requirementManager;
        _analysisManager = analysisManager;
    }

    public async Task<ClaimRequirementSetDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var (set, isDefault) = await _requirementManager.GetAsync(CurrentTenant.GetId(), cancellationToken);
        return ToDto(set, isDefault);
    }

    /// <summary>Saves the checklist and analyzes the tenant's open claims again against it.</summary>
    [Authorize(ClaimPermissions.ManageRequirements)]
    public async Task<ClaimRequirementSetDto> UpdateAsync(UpdateClaimRequirementSetDto input, CancellationToken cancellationToken = default)
    {
        var set = await _requirementManager.ReplaceAsync(CurrentTenant.GetId(),
            input.Documents.Select(d => new DocumentRequirement(d.Category, d.RequiredFields)).ToList(), cancellationToken);
        await _analysisManager.RequestOpenClaimsAsync(CurrentTenant.GetId(), cancellationToken);
        return ToDto(set, isDefault: false);
    }

    private static ClaimRequirementSetDto ToDto(ClaimRequirementSet set, bool isDefault) => new()
    {
        IsDefault = isDefault,
        Documents = set.Documents
            .Select(d => new DocumentRequirementDto { Category = d.Category, RequiredFields = d.RequiredFields.ToList() })
            .ToList()
    };
}
