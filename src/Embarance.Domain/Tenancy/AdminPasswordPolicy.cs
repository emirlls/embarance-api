using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using Volo.Abp.Identity;
using Volo.Abp.Options;
using IdentityUser = Volo.Abp.Identity.IdentityUser;
using IdentityOptions = Microsoft.AspNetCore.Identity.IdentityOptions;

namespace Embarance.Tenancy;

/// <summary>
/// The identity password rules for a new organization's administrator. The tenant data seed creates the
/// administrator without checking the password, so sign-up checks it first.
/// </summary>
public class AdminPasswordPolicy : ITransientDependency
{
    private readonly IdentityUserManager _userManager;
    private readonly IOptions<IdentityOptions> _identityOptions;

    public AdminPasswordPolicy(IdentityUserManager userManager, IOptions<IdentityOptions> identityOptions)
    {
        _userManager = userManager;
        _identityOptions = identityOptions;
    }

    /// <exception cref="AbpIdentityResultException">The password breaks a rule; the message names it.</exception>
    public virtual async Task CheckAsync(string email, string password)
    {
        // The rules are settings; load the current values before checking.
        if (_identityOptions is AbpDynamicOptionsManager<IdentityOptions> dynamicOptions)
        {
            await dynamicOptions.SetAsync();
        }

        var candidate = new IdentityUser(Guid.Empty, OrganizationConstants.AdminUserName, email);
        foreach (var validator in _userManager.PasswordValidators)
        {
            (await validator.ValidateAsync(_userManager, candidate, password)).CheckErrors();
        }
    }
}
