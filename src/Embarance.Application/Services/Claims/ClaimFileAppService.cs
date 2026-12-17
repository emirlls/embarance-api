using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Access;
using Embarance.Claims;
using Embarance.Constants;
using Embarance.Dashboard;
using Embarance.Dtos.Claims;
using Embarance.Mappings;
using Embarance.Permissions.Claims;
using Embarance.Permissions.Documents;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Embarance.Services.Claims;

[Authorize(ClaimPermissions.Default)]
public class ClaimFileAppService : EmbaranceAppService, IClaimFileAppService
{
    private readonly IClaimFileRepository _claimFileRepository;
    private readonly ClaimFileManager _claimFileManager;
    private readonly ClaimAccessGuard _accessGuard;
    private readonly ClaimTimeline _timeline;
    private readonly IClaimOverviewReader _overviewReader;

    public ClaimFileAppService(
        IClaimFileRepository claimFileRepository,
        ClaimFileManager claimFileManager,
        ClaimAccessGuard accessGuard,
        ClaimTimeline timeline,
        IClaimOverviewReader overviewReader
    )
    {
        _claimFileRepository = claimFileRepository;
        _claimFileManager = claimFileManager;
        _accessGuard = accessGuard;
        _timeline = timeline;
        _overviewReader = overviewReader;
    }

    public async Task<PagedResultDto<ClaimFileDto>> GetListAsync(ClaimFileListInput input, CancellationToken cancellationToken = default)
    {
        var sorting = ClaimFileSorting.Normalize(input.Sorting);
        var filter = new ClaimFileFilter(input.Filter, input.Status, input.Priority, input.AssignedUserId,
            await _accessGuard.GetVisibleToUserIdAsync());

        var totalCount = await _claimFileRepository.GetCountAsync(filter, cancellationToken);
        var claims = await _claimFileRepository.GetPagedListAsync(filter, sorting, input.SkipCount, input.MaxResultCount, cancellationToken);
        var indicators = await _overviewReader.GetIndicatorsAsync(claims.Select(c => c.Id).ToList(), cancellationToken);
        return new PagedResultDto<ClaimFileDto>(totalCount, claims.Select(c =>
        {
            var dto = c.ToDto();
            var indicator = indicators.GetValueOrDefault(c.Id, ClaimIndicators.None);
            dto.MissingDocumentCount = indicator.MissingDocuments;
            dto.NeedsReview = indicator.NeedsReview;
            return dto;
        }).ToList());
    }

    public async Task<ClaimFileDetailDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => (await _accessGuard.GetClaimAsync(id, cancellationToken)).ToDetailDto();

    [Authorize(ClaimPermissions.Create)]
    public async Task<ClaimFileDetailDto> CreateAsync(CreateClaimFileDto input, CancellationToken cancellationToken = default)
    {
        var claim = await _claimFileManager.CreateAsync(input.ToDetails(), input.Priority, input.SlaDueAt, CurrentUser.Id, cancellationToken);
        await PublishClaimChangedAsync(claim.TenantId!.Value, claim.Id);
        return claim.ToDetailDto();
    }

    [Authorize(ClaimPermissions.Update)]
    public async Task<ClaimFileDetailDto> UpdateAsync(Guid id, UpdateClaimFileDto input, CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(id, cancellationToken);
        claim.UpdateDetails(input.ToDetails());
        claim.SetPriority(input.Priority, input.SlaDueAt);
        await _claimFileRepository.UpdateAsync(claim, autoSave: true, cancellationToken);
        await PublishClaimChangedAsync(claim.TenantId!.Value, claim.Id);
        return claim.ToDetailDto();
    }

    [Authorize(ClaimPermissions.Assign)]
    public async Task<ClaimFileDetailDto> AssignAsync(Guid id, AssignClaimFileDto input, CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(id, cancellationToken);
        await _claimFileManager.AssignAsync(claim, input.UserId, cancellationToken);
        await _claimFileRepository.UpdateAsync(claim, autoSave: true, cancellationToken);
        return claim.ToDetailDto();
    }

    [Authorize(ClaimPermissions.ChangeStatus)]
    public async Task<ClaimFileDetailDto> ChangeStatusAsync(Guid id, ChangeClaimStatusDto input, CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(id, cancellationToken);
        claim.ChangeStatus(input.Status, CurrentUser.Id, input.Note, Clock.Now);
        await _claimFileRepository.UpdateAsync(claim, autoSave: true, cancellationToken);
        return claim.ToDetailDto();
    }

    public async Task<ListResultDto<ClaimTimelineEntryDto>> GetTimelineAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _accessGuard.GetClaimAsync(id, cancellationToken);
        var claim = await _claimFileRepository.FindWithHistoryAsync(id, cancellationToken)
                    ?? throw new BusinessException(ExceptionCodes.Claim.NotFound);

        var canViewSensitiveData = await AuthorizationService.IsGrantedAsync(DocumentPermissions.ViewSensitiveData);
        return new ListResultDto<ClaimTimelineEntryDto>(await _timeline.GetAsync(claim, canViewSensitiveData, cancellationToken));
    }
}
