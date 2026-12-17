using System;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Embarance.Identity;

/// <summary>
/// A platform account's place in one organization (tenant) and its role there. Accounts live on the platform side and
/// can belong to several organizations; what a member may do in an organization comes from this role alone.
/// </summary>
public class OrganizationMembership : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public EmbaranceRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime JoinedAt { get; private set; }

    public bool IsAdmin => IsActive && Role == EmbaranceRole.TenantAdmin;

    protected OrganizationMembership()
    {
    }

    public OrganizationMembership(Guid id, Guid tenantId, Guid userId, EmbaranceRole role, DateTime joinedAt) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        UserId = Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Role = EnsureKnown(role);
        IsActive = true;
        JoinedAt = joinedAt;
    }

    /// <summary>Use <see cref="MembershipManager"/>: the organization must keep an administrator.</summary>
    internal void ChangeRole(EmbaranceRole role)
    {
        Role = EnsureKnown(role);
    }

    /// <summary>Use <see cref="MembershipManager"/>: the organization must keep an administrator.</summary>
    internal void Deactivate()
    {
        IsActive = false;
    }

    internal void Activate(EmbaranceRole role)
    {
        Role = EnsureKnown(role);
        IsActive = true;
    }

    private static EmbaranceRole EnsureKnown(EmbaranceRole role) => Enum.IsDefined(role)
        ? role
        : throw new BusinessException(ExceptionCodes.Membership.InvalidRole);
}
