using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Findings;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Findings;

public interface IClaimAnalysisAppService : IApplicationService
{
    /// <summary>The incident summary, documents, key facts, missing items, differences, review points and checklist.</summary>
    Task<ClaimAnalysisDto> GetAsync(Guid claimId, CancellationToken cancellationToken = default);

    /// <summary>Analyzes the claim again shortly (it also happens by itself when documents or the claim change).</summary>
    Task<ClaimAnalysisDto> AnalyzeAsync(Guid claimId, CancellationToken cancellationToken = default);

    Task<ListResultDto<ClaimFindingDto>> GetFindingsAsync(Guid claimId, bool includeRetired = false, CancellationToken cancellationToken = default);

    Task<ClaimFindingDto> ReviewFindingAsync(Guid id, ReviewFindingDto input, CancellationToken cancellationToken = default);

    /// <summary>Open claims waiting for a person: open findings or documents in review, most severe first.</summary>
    Task<PagedResultDto<ReviewQueueItemDto>> GetReviewQueueAsync(PagedResultRequestDto input, CancellationToken cancellationToken = default);
}
