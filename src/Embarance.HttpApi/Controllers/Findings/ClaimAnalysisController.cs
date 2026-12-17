using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Findings;
using Embarance.Permissions.Claims;
using Embarance.Permissions.Documents;
using Embarance.Services.Findings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Embarance.Controllers.Findings;

[Authorize(ClaimPermissions.Default)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route(EmbaranceRemoteServiceConsts.RoutePrefix)]
public class ClaimAnalysisController : EmbaranceController, IClaimAnalysisAppService
{
    private readonly IClaimAnalysisAppService _analysisAppService;

    public ClaimAnalysisController(IClaimAnalysisAppService analysisAppService)
    {
        _analysisAppService = analysisAppService;
    }

    /// <summary>The claim's summary, key facts, missing items, differences, review points and checklist.</summary>
    [HttpGet("claims/{claimId:guid}/analysis")]
    public Task<ClaimAnalysisDto> GetAsync(Guid claimId, CancellationToken cancellationToken = default)
        => _analysisAppService.GetAsync(claimId, cancellationToken);

    /// <summary>Analyzes the claim again shortly.</summary>
    [HttpPost("claims/{claimId:guid}/analyze")]
    public Task<ClaimAnalysisDto> AnalyzeAsync(Guid claimId, CancellationToken cancellationToken = default)
        => _analysisAppService.AnalyzeAsync(claimId, cancellationToken);

    [HttpGet("claims/{claimId:guid}/findings")]
    public Task<ListResultDto<ClaimFindingDto>> GetFindingsAsync(Guid claimId, [FromQuery] bool includeRetired = false,
        CancellationToken cancellationToken = default)
        => _analysisAppService.GetFindingsAsync(claimId, includeRetired, cancellationToken);

    /// <summary>Confirms, dismisses (with a reason) or reopens a finding.</summary>
    [HttpPost("findings/{id:guid}/review")]
    [Authorize(ClaimPermissions.ReviewFindings)]
    public Task<ClaimFindingDto> ReviewFindingAsync(Guid id, ReviewFindingDto input, CancellationToken cancellationToken = default)
        => _analysisAppService.ReviewFindingAsync(id, input, cancellationToken);

    [HttpGet("review-queue")]
    public Task<PagedResultDto<ReviewQueueItemDto>> GetReviewQueueAsync([FromQuery] PagedResultRequestDto input,
        CancellationToken cancellationToken = default)
        => _analysisAppService.GetReviewQueueAsync(input, cancellationToken);
}
