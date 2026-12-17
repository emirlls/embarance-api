using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Access;
using Embarance.Analysis;
using Embarance.Documents;
using Embarance.Dtos.Reviews;
using Embarance.Mappings;
using Embarance.Permissions.Documents;
using Microsoft.AspNetCore.Authorization;

namespace Embarance.Services.Reviews;

[Authorize(DocumentPermissions.Default)]
public class DocumentReviewAppService : EmbaranceAppService, IDocumentReviewAppService
{
    private readonly ClaimAccessGuard _accessGuard;
    private readonly IClaimDocumentRepository _documentRepository;
    private readonly IDocumentAnalysisRepository _analysisRepository;
    private readonly IFieldDecisionRepository _decisionRepository;

    public DocumentReviewAppService(
        ClaimAccessGuard accessGuard,
        IClaimDocumentRepository documentRepository,
        IDocumentAnalysisRepository analysisRepository,
        IFieldDecisionRepository decisionRepository)
    {
        _accessGuard = accessGuard;
        _documentRepository = documentRepository;
        _analysisRepository = analysisRepository;
        _decisionRepository = decisionRepository;
    }

    public async Task<DocumentReviewDto> GetAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(documentId, cancellationToken);
        var (analysis, decisions) = await LoadAsync(document, cancellationToken);
        return await ToDtoAsync(document, analysis, decisions);
    }

    [Authorize(DocumentPermissions.ReviewFields)]
    public async Task<DocumentReviewDto> DecideFieldAsync(Guid documentId, DecideFieldDto input, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(documentId, cancellationToken);
        var (analysis, decisions) = await LoadAsync(document, cancellationToken);

        var decision = FieldDecision.Create(GuidGenerator.Create(), document, analysis, decisions,
            new FieldDecisionRequest(input.FieldKey, input.Kind, input.Value, input.Note), CurrentUser.Id, Clock.Now);
        await _decisionRepository.InsertAsync(decision, autoSave: true, cancellationToken);
        await PublishClaimChangedAsync(document.TenantId!.Value, document.ClaimFileId);
        return await ToDtoAsync(document, analysis, [.. decisions, decision]);
    }

    [Authorize(DocumentPermissions.ReviewFields)]
    public async Task<DocumentReviewDto> CompleteAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(documentId, cancellationToken);
        var (analysis, decisions) = await LoadAsync(document, cancellationToken);

        document.CompleteReview(analysis, decisions, CurrentUser.Id, Clock.Now);
        await _documentRepository.UpdateAsync(document, autoSave: true, cancellationToken);
        await PublishClaimChangedAsync(document.TenantId!.Value, document.ClaimFileId);
        return await ToDtoAsync(document, analysis, decisions);
    }

    /// <summary>The newest analysis of the current version and the decisions made on it.</summary>
    private async Task<(DocumentAnalysis? Analysis, List<FieldDecision> Decisions)> LoadAsync(ClaimDocument document,
        CancellationToken cancellationToken)
    {
        if (document.CurrentVersion is not { } version)
        {
            return (null, []);
        }

        var analysis = (await _analysisRepository.GetLatestByVersionsAsync([version.Id], cancellationToken)).SingleOrDefault();
        var decisions = await _decisionRepository.GetByVersionsAsync([version.Id], cancellationToken);
        return (analysis, decisions);
    }

    private async Task<DocumentReviewDto> ToDtoAsync(ClaimDocument document, DocumentAnalysis? analysis, List<FieldDecision> decisions)
        => document.ToReviewDto(analysis, decisions, await AuthorizationService.IsGrantedAsync(DocumentPermissions.ViewSensitiveData));
}
