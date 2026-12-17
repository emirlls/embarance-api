using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Findings;
using Embarance.Permissions.Claims;
using Embarance.Services.Findings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace Embarance.Controllers.Findings;

[Authorize(ClaimPermissions.Default)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route(EmbaranceRemoteServiceConsts.RoutePrefix + "/claim-requirements")]
public class ClaimRequirementController : EmbaranceController, IClaimRequirementAppService
{
    private readonly IClaimRequirementAppService _requirementAppService;

    public ClaimRequirementController(IClaimRequirementAppService requirementAppService)
    {
        _requirementAppService = requirementAppService;
    }

    [HttpGet]
    public Task<ClaimRequirementSetDto> GetAsync(CancellationToken cancellationToken = default)
        => _requirementAppService.GetAsync(cancellationToken);

    [HttpPut]
    [Authorize(ClaimPermissions.ManageRequirements)]
    public Task<ClaimRequirementSetDto> UpdateAsync(UpdateClaimRequirementSetDto input, CancellationToken cancellationToken = default)
        => _requirementAppService.UpdateAsync(input, cancellationToken);
}
