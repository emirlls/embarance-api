using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Claims;
using Embarance.Constants;
using Embarance.Documents;
using Embarance.Permissions.Claims;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Users;

namespace Embarance.Access;

/// <summary>
/// Decides which claim files the current user may see: the whole tenant with <see cref="ClaimPermissions.ViewAll"/>,
/// otherwise only those assigned to them. Records outside that scope, and those of other tenants (removed by the
/// tenant filter), answer "not found" so their existence is not revealed.
/// </summary>
public class ClaimAccessGuard : ITransientDependency
{
    private readonly IClaimFileRepository _claimFileRepository;
    private readonly IClaimDocumentRepository _documentRepository;
    private readonly IPermissionChecker _permissionChecker;
    private readonly ICurrentUser _currentUser;

    public ClaimAccessGuard(
        IClaimFileRepository claimFileRepository,
        IClaimDocumentRepository documentRepository,
        IPermissionChecker permissionChecker,
        ICurrentUser currentUser
    )
    {
        _claimFileRepository = claimFileRepository;
        _documentRepository = documentRepository;
        _permissionChecker = permissionChecker;
        _currentUser = currentUser;
    }

    /// <returns><c>null</c> when the user sees every claim, otherwise the user whose assigned claims are visible.</returns>
    public async Task<Guid?> GetVisibleToUserIdAsync()
    {
        return await _permissionChecker.IsGrantedAsync(ClaimPermissions.ViewAll)
            ? null
            : _currentUser.GetId();
    }

    public async Task<ClaimFile> GetClaimAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var claim = await _claimFileRepository.FindAsync(id, includeDetails: false, cancellationToken);
        if (claim is null || !await CanSeeAsync(claim))
        {
            throw new BusinessException(ExceptionCodes.Claim.NotFound);
        }

        return claim;
    }

    /// <returns>The document with its versions and the claim it belongs to.</returns>
    public async Task<(ClaimDocument Document, ClaimFile Claim)> GetDocumentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var document = await _documentRepository.FindAsync(id, includeDetails: true, cancellationToken);
        var claim = document is null ? null : await _claimFileRepository.FindAsync(document.ClaimFileId, includeDetails: false, cancellationToken);
        if (document is null || claim is null || !await CanSeeAsync(claim))
        {
            throw new BusinessException(ExceptionCodes.Document.NotFound);
        }

        return (document, claim);
    }

    /// <summary>Throws <paramref name="notFoundCode"/> unless the user may see the claim a record belongs to.</summary>
    public async Task EnsureClaimVisibleAsync(Guid claimId, string notFoundCode, CancellationToken cancellationToken = default)
    {
        var claim = await _claimFileRepository.FindAsync(claimId, includeDetails: false, cancellationToken);
        if (claim is null || !await CanSeeAsync(claim))
        {
            throw new BusinessException(notFoundCode);
        }
    }

    public async Task<bool> CanSeeAsync(ClaimFile claim)
    {
        var visibleToUserId = await GetVisibleToUserIdAsync();
        return visibleToUserId is null || claim.AssignedUserId == visibleToUserId;
    }
}
