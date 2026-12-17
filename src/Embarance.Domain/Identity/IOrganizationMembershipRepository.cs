using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Identity;

public interface IOrganizationMembershipRepository : IRepository<OrganizationMembership, Guid>
{
    /// <summary>The account's membership in the current organization, active or not.</summary>
    Task<OrganizationMembership?> FindByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Whether the account is an active member of the current organization.</summary>
    Task<bool> IsActiveMemberAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Active administrators of the current organization.</summary>
    Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default);

    /// <summary>The account's active memberships in every organization, whatever organization is current.</summary>
    Task<List<OrganizationMembership>> GetActiveOfUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Every active membership of every organization, for bringing permissions up to date.</summary>
    Task<List<OrganizationMembership>> GetAllActiveAsync(CancellationToken cancellationToken = default);
}
