using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Access;
using Embarance.Constants;
using Embarance.Analysis;
using Embarance.Documents;
using Embarance.Dtos.Analysis;
using Embarance.Dtos.Documents;
using Embarance.Mappings;
using Embarance.Permissions.Documents;
using Embarance.Processing;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Content;

namespace Embarance.Services.Documents;

[Authorize(DocumentPermissions.Default)]
public class ClaimDocumentAppService : EmbaranceAppService, IClaimDocumentAppService
{
    private readonly IClaimDocumentRepository _documentRepository;
    private readonly ClaimDocumentManager _documentManager;
    private readonly ClaimAccessGuard _accessGuard;
    private readonly IDocumentProcessingJobRepository _jobRepository;
    private readonly IDocumentPageRepository _pageRepository;
    private readonly DocumentProcessingManager _processingManager;
    private readonly IDocumentAnalysisRepository _analysisRepository;

    public ClaimDocumentAppService(
        IClaimDocumentRepository documentRepository,
        ClaimDocumentManager documentManager,
        ClaimAccessGuard accessGuard,
        IDocumentProcessingJobRepository jobRepository,
        IDocumentPageRepository pageRepository,
        DocumentProcessingManager processingManager,
        IDocumentAnalysisRepository analysisRepository
    )
    {
        _documentRepository = documentRepository;
        _documentManager = documentManager;
        _accessGuard = accessGuard;
        _jobRepository = jobRepository;
        _pageRepository = pageRepository;
        _processingManager = processingManager;
        _analysisRepository = analysisRepository;
    }

    [Authorize(DocumentPermissions.Upload)]
    public async Task<ClaimDocumentDto> UploadAsync(Guid claimId, UploadClaimDocumentDto input, CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(claimId, cancellationToken);
        var content = await ReadAsync(input.File, cancellationToken);

        var document = await _documentManager.UploadAsync(claim, input.File.FileName ?? string.Empty, content,
            input.Category, CurrentUser.Id, cancellationToken);
        return document.ToDto();
    }

    [Authorize(DocumentPermissions.Upload)]
    public async Task<ClaimDocumentDto> UploadVersionAsync(Guid id, UploadDocumentVersionDto input, CancellationToken cancellationToken = default)
    {
        var (document, claim) = await _accessGuard.GetDocumentAsync(id, cancellationToken);
        var content = await ReadAsync(input.File, cancellationToken);

        await _documentManager.AddVersionAsync(claim, document, input.File.FileName ?? string.Empty, content, CurrentUser.Id, cancellationToken);
        return document.ToDto();
    }

    public async Task<ListResultDto<ClaimDocumentDto>> GetListAsync(Guid claimId, CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(claimId, cancellationToken);
        var documents = await _documentRepository.GetListByClaimAsync(claim.Id, cancellationToken);
        var jobs = await _jobRepository.GetLatestByDocumentsAsync(documents.Select(d => d.Id).ToList(), cancellationToken);
        return new ListResultDto<ClaimDocumentDto>(documents.Select(d => d.ToDto(jobs.GetValueOrDefault(d.Id))).ToList());
    }

    public async Task<ClaimDocumentDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(id, cancellationToken);
        return await ToDtoAsync(document, cancellationToken);
    }

    public async Task<ListResultDto<DocumentPageDto>> GetPagesAsync(Guid id, int? versionNumber, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(id, cancellationToken);
        var version = FindVersion(document, versionNumber);
        var pages = await _pageRepository.GetListByVersionAsync(version.Id, cancellationToken);
        var canViewSensitiveData = await CanViewSensitiveDataAsync();
        return new ListResultDto<DocumentPageDto>(pages.Select(p => p.ToDto(canViewSensitiveData)).ToList());
    }

    [Authorize(DocumentPermissions.Reprocess)]
    public async Task<ClaimDocumentDto> ReprocessAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(id, cancellationToken);
        var job = await _processingManager.ReprocessAsync(document, cancellationToken);
        await _documentRepository.UpdateAsync(document, autoSave: true, cancellationToken);
        return document.ToDto(job);
    }

    public async Task<DocumentAnalysisDto> GetAnalysisAsync(Guid id, int? versionNumber, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(id, cancellationToken);
        var version = FindVersion(document, versionNumber);
        var analysis = (await _analysisRepository.GetLatestByVersionsAsync([version.Id], cancellationToken)).SingleOrDefault()
                       ?? throw new BusinessException(ExceptionCodes.Document.AnalysisNotFound);
        return analysis.ToDto(version.VersionNumber, await CanViewSensitiveDataAsync());
    }

    public async Task<ListResultDto<ClaimExtractedFieldDto>> GetClaimExtractedFieldsAsync(Guid claimId,
        CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(claimId, cancellationToken);
        // Rejected and archived documents are no evidence for the claim.
        var documents = (await _documentRepository.GetListByClaimAsync(claim.Id, cancellationToken))
            .Where(d => d.IsEditable && d.CurrentVersion is not null)
            .OrderBy(d => d.CreationTime)
            .ToList();
        var analyses = (await _analysisRepository.GetLatestByVersionsAsync(
                documents.Select(d => d.CurrentVersion!.Id).ToList(), cancellationToken))
            .ToDictionary(a => a.DocumentVersionId);
        var canViewSensitiveData = await CanViewSensitiveDataAsync();

        return new ListResultDto<ClaimExtractedFieldDto>(documents
            .Where(d => analyses.ContainsKey(d.CurrentVersion!.Id))
            .SelectMany(d => analyses[d.CurrentVersion!.Id].Fields
                .OrderBy(f => f.PageNumber).ThenBy(f => f.Key)
                .Select(f => f.ToClaimFieldDto(analyses[d.CurrentVersion!.Id], d, d.CurrentVersion!, canViewSensitiveData)))
            .ToList());
    }

    [Authorize(DocumentPermissions.Download)]
    public async Task<IRemoteStreamContent> DownloadAsync(Guid id, int? versionNumber, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(id, cancellationToken);
        var version = FindVersion(document, versionNumber);

        var stream = await _documentManager.GetContentAsync(version, cancellationToken);
        return new RemoteStreamContent(stream, version.FileName, version.ContentType, version.SizeInBytes);
    }

    [Authorize(DocumentPermissions.Classify)]
    public async Task<ClaimDocumentDto> ChangeCategoryAsync(Guid id, ChangeDocumentCategoryDto input, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(id, cancellationToken);
        document.ChangeCategory(input.Category);
        await _documentRepository.UpdateAsync(document, autoSave: true, cancellationToken);
        await PublishClaimChangedAsync(document.TenantId!.Value, document.ClaimFileId);
        return await ToDtoAsync(document, cancellationToken);
    }

    [Authorize(DocumentPermissions.Reject)]
    public async Task<ClaimDocumentDto> RejectAsync(Guid id, RejectDocumentDto input, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(id, cancellationToken);
        document.Reject(input.Reason, CurrentUser.Id, Clock.Now);
        await _documentRepository.UpdateAsync(document, autoSave: true, cancellationToken);
        await PublishClaimChangedAsync(document.TenantId!.Value, document.ClaimFileId);
        return await ToDtoAsync(document, cancellationToken);
    }

    [Authorize(DocumentPermissions.Archive)]
    public async Task<ClaimDocumentDto> ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(id, cancellationToken);
        document.Archive();
        await _documentRepository.UpdateAsync(document, autoSave: true, cancellationToken);
        await PublishClaimChangedAsync(document.TenantId!.Value, document.ClaimFileId);
        return await ToDtoAsync(document, cancellationToken);
    }

    private Task<bool> CanViewSensitiveDataAsync() => AuthorizationService.IsGrantedAsync(DocumentPermissions.ViewSensitiveData);

    private async Task<ClaimDocumentDto> ToDtoAsync(ClaimDocument document, CancellationToken cancellationToken)
    {
        var jobs = await _jobRepository.GetLatestByDocumentsAsync([document.Id], cancellationToken);
        return document.ToDto(jobs.GetValueOrDefault(document.Id));
    }

    private static DocumentVersion FindVersion(ClaimDocument document, int? versionNumber)
    {
        var number = versionNumber ?? document.CurrentVersionNumber;
        return document.Versions.FirstOrDefault(v => v.VersionNumber == number)
               ?? throw new BusinessException(ExceptionCodes.Document.NotFound);
    }

    /// <summary>Reads at most one byte over the limit, so an oversized upload is rejected without buffering it whole.</summary>
    private static async Task<byte[]> ReadAsync(IRemoteStreamContent file, CancellationToken cancellationToken)
    {
        await using var source = file.GetStream();
        using var buffer = new System.IO.MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await source.ReadAsync(chunk, cancellationToken)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > DocumentConstants.MaxFileSizeBytes)
            {
                throw new BusinessException(ExceptionCodes.Document.FileTooLarge)
                    .WithData(ExceptionDataKeys.MaxSizeInMegabytes, DocumentConstants.MaxFileSizeInMegabytes);
            }
        }

        return buffer.ToArray();
    }
}
