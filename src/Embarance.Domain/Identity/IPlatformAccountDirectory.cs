using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Identity;

namespace Embarance.Identity;

/// <summary>
/// Accounts live on the platform side, one per person, whatever organization is current; user names and e-mail
/// addresses are unique across the platform.
/// </summary>
public interface IPlatformAccountDirectory
{
    /// <summary>The account with this user name or e-mail address.</summary>
    Task<IdentityUser?> FindAsync(string userNameOrEmail);

    Task<List<IdentityUser>> GetListAsync(IReadOnlyCollection<Guid> ids);

    /// <summary>Opens an account after the identity rules accept the user name, e-mail and password.</summary>
    /// <exception cref="Volo.Abp.BusinessException">The user name or the e-mail address is someone else's.</exception>
    /// <exception cref="AbpIdentityResultException">An identity rule (password, user name characters) is broken.</exception>
    Task<IdentityUser> CreateAsync(NewAccount account);

    /// <summary>Every account of the platform. The platform has hundreds of accounts, not millions.</summary>
    Task<List<IdentityUser>> GetAllAsync();

    /// <summary>The accounts with the platform administrator role.</summary>
    Task<HashSet<Guid>> GetPlatformAdminIdsAsync();

    /// <summary>Enables or disables signing in; a disabled account keeps its memberships.</summary>
    /// <exception cref="Volo.Abp.Domain.Entities.EntityNotFoundException">There is no such account.</exception>
    Task SetActiveAsync(Guid id, bool isActive);
}

public sealed record NewAccount(string UserName, string Email, string Password, string? Name = null, string? Surname = null);
