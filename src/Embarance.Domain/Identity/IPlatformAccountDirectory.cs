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
}

public sealed record NewAccount(string UserName, string Email, string Password, string? Name = null, string? Surname = null);
