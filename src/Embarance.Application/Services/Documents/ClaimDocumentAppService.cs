using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Access;
using Embarance.Constants;
using Embarance.Documents;
using Embarance.Dtos.Documents;
using Embarance.Mappings;
using Embarance.Permissions.Documents;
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

    public ClaimDocumentAppService(
        IClaimDocumentRepository documentRepository,
        ClaimDocumentManager documentManager,
        ClaimAccessGuard accessGuard
    )
    {
        _documentRepository = documentRepository;
        _documentManager = documentManager;
        _accessGuard = accessGuard;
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
        return new ListResultDto<ClaimDocumentDto>(documents.Select(d => d.ToDto()).ToList());
    }

    public async Task<ClaimDocumentDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => (await _accessGuard.GetDocumentAsync(id, cancellationToken)).Document.ToDto();

    [Authorize(DocumentPermissions.Download)]
    public async Task<IRemoteStreamContent> DownloadAsync(Guid id, int? versionNumber, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(id, cancellationToken);
        var number = versionNumber ?? document.CurrentVersionNumber;
        var version = document.Versions.FirstOrDefault(v => v.VersionNumber == number)
                      ?? throw new BusinessException(ExceptionCodes.Document.NotFound);

        var stream = await _documentManager.GetContentAsync(version, cancellationToken);
        return new RemoteStreamContent(stream, version.FileName, version.ContentType, version.SizeInBytes);
    }

    [Authorize(DocumentPermissions.Classify)]
    public async Task<ClaimDocumentDto> ChangeCategoryAsync(Guid id, ChangeDocumentCategoryDto input, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(id, cancellationToken);
        document.ChangeCategory(input.Category);
        await _documentRepository.UpdateAsync(document, autoSave: true, cancellationToken);
        return document.ToDto();
    }

    [Authorize(DocumentPermissions.Reject)]
    public async Task<ClaimDocumentDto> RejectAsync(Guid id, RejectDocumentDto input, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(id, cancellationToken);
        document.Reject(input.Reason);
        await _documentRepository.UpdateAsync(document, autoSave: true, cancellationToken);
        return document.ToDto();
    }

    [Authorize(DocumentPermissions.Archive)]
    public async Task<ClaimDocumentDto> ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var (document, _) = await _accessGuard.GetDocumentAsync(id, cancellationToken);
        document.Archive();
        await _documentRepository.UpdateAsync(document, autoSave: true, cancellationToken);
        return document.ToDto();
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
