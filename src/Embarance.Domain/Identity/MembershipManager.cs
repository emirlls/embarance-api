using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Embarance.Identity;

/// <summary>
/// Adds accounts to the current organization and changes their memberships, keeping the member's permissions in step
/// with the role. Members cannot change their own membership, and the organization always keeps an administrator.
/// </summary>
public class MembershipManager : DomainService
{
    private readonly IOrganizationMembershipRepository _membershipRepository;
    private readonly IMembershipPermissionGrantor _permissionGrantor;

    public MembershipManager(IOrganizationMembershipRepository membershipRepository, IMembershipPermissionGrantor permissionGrantor)
    {
        _membershipRepository = membershipRepository;
        _permissionGrantor = permissionGrantor;
    }

    /// <summary>Makes the account a member with the role; a former member comes back.</summary>
    public async Task<OrganizationMembership> AddAsync(Guid userId, EmbaranceRole role, CancellationToken cancellationToken = default)
    {
        var tenantId = CurrentTenant.Id ?? throw new BusinessException(ExceptionCodes.Tenant.Required);
        var membership = await _membershipRepository.FindByUserAsync(userId, cancellationToken);
        if (membership is null)
        {
            membership = await _membershipRepository.InsertAsync(
                new OrganizationMembership(GuidGenerator.Create(), tenantId, userId, role, Clock.Now), autoSave: true, cancellationToken);
        }
        else if (membership.IsActive)
        {
            throw new BusinessException(ExceptionCodes.Membership.AlreadyMember);
        }
        else
        {
            membership.Activate(role);
            await _membershipRepository.UpdateAsync(membership, autoSave: true, cancellationToken);
        }

        await _permissionGrantor.GrantAsync(tenantId, userId, role);
        return membership;
    }

    public async Task ChangeRoleAsync(OrganizationMembership membership, EmbaranceRole role, Guid actingUserId,
        CancellationToken cancellationToken = default)
    {
        EnsureNotOwn(membership, actingUserId);
        if (role != EmbaranceRole.TenantAdmin)
        {
            await EnsureAnotherAdminRemainsAsync(membership, cancellationToken);
        }

        membership.ChangeRole(role);
        await _membershipRepository.UpdateAsync(membership, autoSave: true, cancellationToken);
        if (membership.IsActive)
        {
            await _permissionGrantor.GrantAsync(membership.TenantId!.Value, membership.UserId, role);
        }
    }

    public async Task DeactivateAsync(OrganizationMembership membership, Guid actingUserId, CancellationToken cancellationToken = default)
    {
        EnsureNotOwn(membership, actingUserId);
        await EnsureAnotherAdminRemainsAsync(membership, cancellationToken);

        membership.Deactivate();
        await _membershipRepository.UpdateAsync(membership, autoSave: true, cancellationToken);
        await _permissionGrantor.RevokeAsync(membership.TenantId!.Value, membership.UserId);
    }

    public async Task ActivateAsync(OrganizationMembership membership, EmbaranceRole role, CancellationToken cancellationToken = default)
    {
        membership.Activate(role);
        await _membershipRepository.UpdateAsync(membership, autoSave: true, cancellationToken);
        await _permissionGrantor.GrantAsync(membership.TenantId!.Value, membership.UserId, role);
    }

    private static void EnsureNotOwn(OrganizationMembership membership, Guid actingUserId)
    {
        if (membership.UserId == actingUserId)
        {
            throw new BusinessException(ExceptionCodes.Membership.OwnMembership);
        }
    }

    private async Task EnsureAnotherAdminRemainsAsync(OrganizationMembership membership, CancellationToken cancellationToken)
    {
        if (membership.IsAdmin && await _membershipRepository.CountActiveAdminsAsync(cancellationToken) <= 1)
        {
            throw new BusinessException(ExceptionCodes.Membership.LastAdmin);
        }
    }
}
