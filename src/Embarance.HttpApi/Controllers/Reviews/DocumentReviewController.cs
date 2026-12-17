using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Reviews;
using Embarance.Permissions.Documents;
using Embarance.Services.Reviews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace Embarance.Controllers.Reviews;

[Authorize(DocumentPermissions.Default)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route(EmbaranceRemoteServiceConsts.RoutePrefix)]
public class DocumentReviewController : EmbaranceController, IDocumentReviewAppService
{
    private readonly IDocumentReviewAppService _reviewAppService;

    public DocumentReviewController(IDocumentReviewAppService reviewAppService)
    {
        _reviewAppService = reviewAppService;
    }

    /// <summary>The current version's fields as decided, next to what the model read, with every decision.</summary>
    [HttpGet("documents/{documentId:guid}/review")]
    public Task<DocumentReviewDto> GetAsync(Guid documentId, CancellationToken cancellationToken = default)
        => _reviewAppService.GetAsync(documentId, cancellationToken);

    /// <summary>Confirms, corrects (or adds) or rejects one field's value.</summary>
    [HttpPost("documents/{documentId:guid}/review/fields")]
    [Authorize(DocumentPermissions.ReviewFields)]
    public Task<DocumentReviewDto> DecideFieldAsync(Guid documentId, DecideFieldDto input, CancellationToken cancellationToken = default)
        => _reviewAppService.DecideFieldAsync(documentId, input, cancellationToken);

    [HttpPost("documents/{documentId:guid}/review/complete")]
    [Authorize(DocumentPermissions.ReviewFields)]
    public Task<DocumentReviewDto> CompleteAsync(Guid documentId, CancellationToken cancellationToken = default)
        => _reviewAppService.CompleteAsync(documentId, cancellationToken);
}
