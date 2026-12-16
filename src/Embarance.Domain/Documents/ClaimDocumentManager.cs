using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Claims;
using Embarance.Constants;
using Embarance.Enums;
using Embarance.Etos;
using Volo.Abp;
using Volo.Abp.BlobStoring;
using Volo.Abp.Domain.Services;
using Volo.Abp.EventBus.Distributed;
using Microsoft.Extensions.Logging;
using Volo.Abp.Uow;

namespace Embarance.Documents;

/// <summary>
/// Stores uploaded files and their metadata together. The object is written first; if the transaction then fails,
/// the object is removed again, so no row points at a missing file and no file is left without a row.
/// Every stored version publishes <see cref="DocumentUploadedEto"/> through the outbox of the same transaction.
/// </summary>
public class ClaimDocumentManager : DomainService
{
    private readonly IDocumentFileInspector _fileInspector;
    private readonly IBlobContainer<ClaimDocumentContainer> _blobContainer;
    private readonly IClaimDocumentRepository _documentRepository;
    private readonly IDistributedEventBus _distributedEventBus;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public ClaimDocumentManager(
        IDocumentFileInspector fileInspector,
        IBlobContainer<ClaimDocumentContainer> blobContainer,
        IClaimDocumentRepository documentRepository,
        IDistributedEventBus distributedEventBus,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        _fileInspector = fileInspector;
        _blobContainer = blobContainer;
        _documentRepository = documentRepository;
        _distributedEventBus = distributedEventBus;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public async Task<ClaimDocument> UploadAsync(ClaimFile claim, string fileName, byte[] content,
        DocumentCategory category, Guid? userId, CancellationToken cancellationToken = default)
    {
        claim.EnsureOpen();
        var file = _fileInspector.Inspect(fileName, content);
        var tenantId = claim.TenantId ?? throw new BusinessException(ExceptionCodes.Tenant.Required);

        var document = new ClaimDocument(GuidGenerator.Create(), tenantId, claim.Id, category);
        await StoreVersionAsync(document, file, content, userId, cancellationToken);
        return await _documentRepository.InsertAsync(document, cancellationToken: cancellationToken);
    }

    public async Task<ClaimDocument> AddVersionAsync(ClaimFile claim, ClaimDocument document, string fileName,
        byte[] content, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (document.ClaimFileId != claim.Id)
        {
            throw new ArgumentException("The document does not belong to the claim.", nameof(document));
        }

        claim.EnsureOpen();
        var file = _fileInspector.Inspect(fileName, content);
        await StoreVersionAsync(document, file, content, userId, cancellationToken);
        return await _documentRepository.UpdateAsync(document, cancellationToken: cancellationToken);
    }

    public Task<Stream> GetContentAsync(DocumentVersion version, CancellationToken cancellationToken = default)
        => _blobContainer.GetAsync(version.StorageKey, cancellationToken);

    private async Task StoreVersionAsync(ClaimDocument document, InspectedFile file, byte[] content, Guid? userId,
        CancellationToken cancellationToken)
    {
        var versionId = GuidGenerator.Create();
        var storageKey = BuildStorageKey(document, versionId);
        var version = document.AddVersion(versionId, file, storageKey, userId, Clock.Now);

        await _blobContainer.SaveAsync(storageKey, content, overrideExisting: false, cancellationToken);
        RemoveObjectIfTransactionFails(storageKey);

        await _distributedEventBus.PublishAsync(new DocumentUploadedEto
        {
            TenantId = document.TenantId!.Value,
            ClaimFileId = document.ClaimFileId,
            ClaimDocumentId = document.Id,
            DocumentVersionId = version.Id,
            VersionNumber = version.VersionNumber,
            FileType = version.FileType,
            StorageKey = storageKey
        });
    }

    /// <summary>
    /// The blob store already separates tenants (ABP prefixes every multi-tenant container with the tenant), so the key
    /// only places the version under its claim and document.
    /// </summary>
    private static string BuildStorageKey(ClaimDocument document, Guid versionId)
        => $"claims/{document.ClaimFileId:N}/documents/{document.Id:N}/{versionId:N}";

    /// <summary>
    /// The unit of work only raises a synchronous event on failure; the delete is best effort and its own failure must
    /// not hide the original error, so it is awaited inside a handler that swallows and logs exceptions.
    /// </summary>
    private void RemoveObjectIfTransactionFails(string storageKey)
    {
        if (_unitOfWorkManager.Current is not { } unitOfWork)
        {
            return;
        }

        unitOfWork.Failed += async (_, _) =>
        {
            try
            {
                await _blobContainer.DeleteAsync(storageKey);
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "Could not remove the stored object of a failed upload: {StorageKey}", storageKey);
            }
        };
    }
}
