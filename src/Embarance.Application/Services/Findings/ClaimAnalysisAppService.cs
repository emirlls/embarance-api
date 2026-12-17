using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Access;
using Embarance.Claims;
using Embarance.Constants;
using Embarance.Dtos.Findings;
using Embarance.Enums;
using Embarance.Findings;
using Embarance.Mappings;
using Embarance.Permissions.Claims;
using Embarance.Permissions.Documents;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Embarance.Services.Findings;

[Authorize(ClaimPermissions.Default)]
public class ClaimAnalysisAppService : EmbaranceAppService, IClaimAnalysisAppService
{
    private const string DocumentNeedsReview = "DocumentNeedsReview";

    private readonly ClaimAccessGuard _accessGuard;
    private readonly IClaimAnalysisRepository _analysisRepository;
    private readonly IClaimFindingRepository _findingRepository;
    private readonly IClaimFileRepository _claimRepository;
    private readonly ClaimAnalysisInputLoader _inputLoader;

    public ClaimAnalysisAppService(
        ClaimAccessGuard accessGuard,
        IClaimAnalysisRepository analysisRepository,
        IClaimFindingRepository findingRepository,
        IClaimFileRepository claimRepository,
        ClaimAnalysisInputLoader inputLoader)
    {
        _accessGuard = accessGuard;
        _analysisRepository = analysisRepository;
        _findingRepository = findingRepository;
        _claimRepository = claimRepository;
        _inputLoader = inputLoader;
    }

    public async Task<ClaimAnalysisDto> GetAsync(Guid claimId, CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(claimId, cancellationToken);
        return await ToDtoAsync(claim, cancellationToken);
    }

    public async Task<ClaimAnalysisDto> AnalyzeAsync(Guid claimId, CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(claimId, cancellationToken);
        // Through the outbox, like every other change: a clash with a running analysis is retried, not the user's error.
        await PublishClaimChangedAsync(claim.TenantId!.Value, claim.Id);
        return await ToDtoAsync(claim, cancellationToken);
    }

    public async Task<ListResultDto<ClaimFindingDto>> GetFindingsAsync(Guid claimId, bool includeRetired = false,
        CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(claimId, cancellationToken);
        var findings = await _findingRepository.GetByClaimAsync(claim.Id, includeRetired, cancellationToken);
        var canViewSensitiveData = await CanViewSensitiveDataAsync();
        return new ListResultDto<ClaimFindingDto>(findings.Select(f => f.ToDto(canViewSensitiveData)).ToList());
    }

    [Authorize(ClaimPermissions.ReviewFindings)]
    public async Task<ClaimFindingDto> ReviewFindingAsync(Guid id, ReviewFindingDto input, CancellationToken cancellationToken = default)
    {
        var finding = await _findingRepository.FindAsync(id, cancellationToken: cancellationToken)
                      ?? throw new BusinessException(ExceptionCodes.Finding.NotFound);
        try
        {
            await _accessGuard.GetClaimAsync(finding.ClaimFileId, cancellationToken);
        }
        catch (BusinessException exception) when (exception.Code == ExceptionCodes.Claim.NotFound)
        {
            throw new BusinessException(ExceptionCodes.Finding.NotFound);
        }

        finding.Review(input.Status, input.Note, CurrentUser.Id, Clock.Now);
        await _findingRepository.UpdateAsync(finding, cancellationToken: cancellationToken);
        return finding.ToDto(await CanViewSensitiveDataAsync());
    }

    public async Task<PagedResultDto<ReviewQueueItemDto>> GetReviewQueueAsync(PagedResultRequestDto input,
        CancellationToken cancellationToken = default)
    {
        var (total, items) = await _findingRepository.GetReviewQueueAsync(await _accessGuard.GetVisibleToUserIdAsync(),
            input.SkipCount, input.MaxResultCount, cancellationToken);
        var claims = (await _claimRepository.GetListAsync(c => items.Select(i => i.ClaimFileId).Contains(c.Id),
            cancellationToken: cancellationToken)).ToDictionary(c => c.Id);
        return new PagedResultDto<ReviewQueueItemDto>(total,
            items.Where(i => claims.ContainsKey(i.ClaimFileId)).Select(i => i.ToDto(claims[i.ClaimFileId])).ToList());
    }

    private async Task<ClaimAnalysisDto> ToDtoAsync(ClaimFile claim, CancellationToken cancellationToken)
    {
        var canViewSensitiveData = await CanViewSensitiveDataAsync();
        var analysis = await _analysisRepository.FindByClaimAsync(claim.Id, cancellationToken);
        var input = await _inputLoader.LoadAsync(claim, cancellationToken);
        var findings = (await _findingRepository.GetByClaimAsync(claim.Id, includeRetired: false, cancellationToken))
            .Select(f => f.ToDto(canViewSensitiveData))
            .ToList();
        var active = input.Active.ToList();

        return new ClaimAnalysisDto
        {
            ClaimFileId = claim.Id,
            Status = analysis?.Status,
            RequestedAt = analysis?.RequestedAt,
            CompletedAt = analysis?.CompletedAt,
            LastErrorCode = analysis?.LastErrorCode,
            IncidentSummary = analysis?.Summary
                .Select(s => new SummaryStatementDto
                {
                    Text = Visible(s.Text, canViewSensitiveData), Sources = s.Sources.ToDtos(canViewSensitiveData)
                })
                .ToList() ?? [],
            SummaryModel = analysis?.SummaryModel,
            SummaryPromptVersion = analysis?.SummaryPromptVersion,
            SummaryWarning = analysis?.SummaryWarning,
            Documents = active.Select(d => new SummaryDocumentDto
            {
                Id = d.Document.Id,
                FileName = d.Document.CurrentVersion?.FileName,
                Category = d.Document.Category,
                Status = d.Document.Status
            }).ToList(),
            KeyFacts = ClaimFacts.From(input).Select(f => new KeyFactDto
            {
                Key = f.Key,
                Value = Visible(f.Value, canViewSensitiveData),
                NormalizedValue = Visible(f.NormalizedValue, canViewSensitiveData),
                Sources = f.Evidence.ToDtos(canViewSensitiveData)
            }).ToList(),
            MissingItems = findings.Where(f => f.Kind != FindingKind.Inconsistency).ToList(),
            Inconsistencies = findings.Where(f => f.Kind == FindingKind.Inconsistency).ToList(),
            ReviewPoints = ReviewPoints(findings, active),
            Checklist = Checklist(input)
        };
    }

    private static List<ReviewPointDto> ReviewPoints(List<ClaimFindingDto> findings, List<DocumentState> documents)
        => findings.Where(f => f.ReviewStatus == FindingReviewStatus.Open)
            .Select(f => new ReviewPointDto { FindingId = f.Id, Reason = f.RuleCode, Severity = f.Severity })
            .Concat(documents.Where(d => d.Document.Status == DocumentStatus.NeedsReview)
                .Select(d => new ReviewPointDto { ClaimDocumentId = d.Document.Id, Reason = DocumentNeedsReview }))
            .ToList();

    private static List<ChecklistItemDto> Checklist(ClaimAnalysisInput input)
    {
        var fields = input.ValidFields.ToList();
        return input.Requirements.Documents.Select(r => new ChecklistItemDto
        {
            Category = r.Category,
            IsPresent = input.Active.Any(d => d.Document.Category == r.Category),
            Fields = r.RequiredFields.Select(key => new ChecklistFieldDto
            {
                Key = key,
                IsPresent = fields.Any(x => x.State.Document.Category == r.Category && x.Field.Key == key)
            }).ToList()
        }).ToList();
    }

    private static string Visible(string value, bool canViewSensitiveData)
        => canViewSensitiveData ? value : SensitiveText.MaskNationalIds(value);

    private Task<bool> CanViewSensitiveDataAsync() => AuthorizationService.IsGrantedAsync(DocumentPermissions.ViewSensitiveData);
}
