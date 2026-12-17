using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Dtos.Analysis;
using Embarance.Dtos.Documents;
using Embarance.Permissions.Documents;
using Embarance.Services.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Content;

namespace Embarance.Controllers.Documents;

[Authorize(DocumentPermissions.Default)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route(EmbaranceRemoteServiceConsts.RoutePrefix)]
public class ClaimDocumentController : EmbaranceController, IClaimDocumentAppService
{
    private readonly IClaimDocumentAppService _documentAppService;

    public ClaimDocumentController(IClaimDocumentAppService documentAppService)
    {
        _documentAppService = documentAppService;
    }

    /// <summary>Uploads a PDF, JPEG or PNG (multipart field <c>file</c>, at most 25 MB) to the claim.</summary>
    [HttpPost("claims/{claimId:guid}/documents")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(DocumentConstants.RequestSizeLimitInBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = DocumentConstants.RequestSizeLimitInBytes)]
    [Authorize(DocumentPermissions.Upload)]
    public Task<ClaimDocumentDto> UploadAsync(Guid claimId, [FromForm] UploadClaimDocumentDto input, CancellationToken cancellationToken = default)
        => _documentAppService.UploadAsync(claimId, input, cancellationToken);

    /// <summary>Uploads a new version of the document; earlier versions stay available.</summary>
    [HttpPost("documents/{id:guid}/versions")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(DocumentConstants.RequestSizeLimitInBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = DocumentConstants.RequestSizeLimitInBytes)]
    [Authorize(DocumentPermissions.Upload)]
    public Task<ClaimDocumentDto> UploadVersionAsync(Guid id, [FromForm] UploadDocumentVersionDto input, CancellationToken cancellationToken = default)
        => _documentAppService.UploadVersionAsync(id, input, cancellationToken);

    [HttpGet("claims/{claimId:guid}/documents")]
    public Task<ListResultDto<ClaimDocumentDto>> GetListAsync(Guid claimId, CancellationToken cancellationToken = default)
        => _documentAppService.GetListAsync(claimId, cancellationToken);

    [HttpGet("documents/{id:guid}")]
    public Task<ClaimDocumentDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => _documentAppService.GetAsync(id, cancellationToken);

    /// <summary>The original file of a version (the current one when <paramref name="versionNumber"/> is omitted).</summary>
    [HttpGet("documents/{id:guid}/preview")]
    [Authorize(DocumentPermissions.Download)]
    public Task<IRemoteStreamContent> DownloadAsync(Guid id, [FromQuery] int? versionNumber, CancellationToken cancellationToken = default)
        => _documentAppService.DownloadAsync(id, versionNumber, cancellationToken);

    /// <summary>Sets the document type chosen by a person; it is not overwritten by automatic classification.</summary>
    [HttpPost("documents/{id:guid}/classify")]
    [Authorize(DocumentPermissions.Classify)]
    public Task<ClaimDocumentDto> ChangeCategoryAsync(Guid id, [FromBody] ChangeDocumentCategoryDto input, CancellationToken cancellationToken = default)
        => _documentAppService.ChangeCategoryAsync(id, input, cancellationToken);

    [HttpPost("documents/{id:guid}/reject")]
    [Authorize(DocumentPermissions.Reject)]
    public Task<ClaimDocumentDto> RejectAsync(Guid id, [FromBody] RejectDocumentDto input, CancellationToken cancellationToken = default)
        => _documentAppService.RejectAsync(id, input, cancellationToken);

    /// <summary>The extracted page texts (with OCR line positions) of a version; the current one by default.</summary>
    [HttpGet("documents/{id:guid}/pages")]
    [Authorize(DocumentPermissions.Default)]
    public Task<ListResultDto<DocumentPageDto>> GetPagesAsync(Guid id, [FromQuery] int? versionNumber, CancellationToken cancellationToken = default)
        => _documentAppService.GetPagesAsync(id, versionNumber, cancellationToken);

    /// <summary>The category and extracted fields (with their page and source text) of a version; the current one by default.</summary>
    [HttpGet("documents/{id:guid}/analysis")]
    public Task<DocumentAnalysisDto> GetAnalysisAsync(Guid id, [FromQuery] int? versionNumber, CancellationToken cancellationToken = default)
        => _documentAppService.GetAnalysisAsync(id, versionNumber, cancellationToken);

    /// <summary>The fields extracted from the claim's active documents, each with the document it came from.</summary>
    [HttpGet("claims/{claimId:guid}/extracted-fields")]
    public Task<ListResultDto<ClaimExtractedFieldDto>> GetClaimExtractedFieldsAsync(Guid claimId, CancellationToken cancellationToken = default)
        => _documentAppService.GetClaimExtractedFieldsAsync(claimId, cancellationToken);

    /// <summary>Runs text extraction and analysis of the current version again (e.g. after a failure).</summary>
    [HttpPost("documents/{id:guid}/reprocess")]
    [Authorize(DocumentPermissions.Reprocess)]
    public Task<ClaimDocumentDto> ReprocessAsync(Guid id, CancellationToken cancellationToken = default)
        => _documentAppService.ReprocessAsync(id, cancellationToken);

    [HttpPost("documents/{id:guid}/archive")]
    [Authorize(DocumentPermissions.Archive)]
    public Task<ClaimDocumentDto> ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
        => _documentAppService.ArchiveAsync(id, cancellationToken);
}
