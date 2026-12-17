using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Constants;
using Microsoft.AspNetCore.Identity;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Identity;
using IdentityUser = Volo.Abp.Identity.IdentityUser;
using Volo.Abp.MultiTenancy;

namespace Embarance.Identity;

/// <summary>Reads and opens accounts on the platform side with ABP Identity, whatever organization is current.</summary>
public class PlatformAccountDirectory : IPlatformAccountDirectory, ITransientDependency
{
    private readonly IdentityUserManager _userManager;
    private readonly IIdentityUserRepository _userRepository;
    private readonly ICurrentTenant _currentTenant;
    private readonly IGuidGenerator _guidGenerator;

    public PlatformAccountDirectory(
        IdentityUserManager userManager,
        IIdentityUserRepository userRepository,
        ICurrentTenant currentTenant,
        IGuidGenerator guidGenerator)
    {
        _userManager = userManager;
        _userRepository = userRepository;
        _currentTenant = currentTenant;
        _guidGenerator = guidGenerator;
    }

    public async Task<IdentityUser?> FindAsync(string userNameOrEmail)
    {
        var value = userNameOrEmail.Trim();
        using (_currentTenant.Change(null))
        {
            return await _userManager.FindByNameAsync(value) ?? await _userManager.FindByEmailAsync(value);
        }
    }

    public async Task<List<IdentityUser>> GetListAsync(IReadOnlyCollection<Guid> ids)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        using (_currentTenant.Change(null))
        {
            return (await _userRepository.GetListByIdsAsync(ids.Distinct())).Where(u => u.TenantId is null).ToList();
        }
    }

    public async Task<IdentityUser> CreateAsync(NewAccount account)
    {
        using (_currentTenant.Change(null))
        {
            var userName = account.UserName.Trim();
            var email = account.Email.Trim();
            if (await _userManager.FindByNameAsync(userName) is not null)
            {
                throw new BusinessException(ExceptionCodes.Account.UserNameTaken);
            }

            if (await _userManager.FindByEmailAsync(email) is not null)
            {
                throw new BusinessException(ExceptionCodes.Account.EmailTaken);
            }

            var user = new IdentityUser(_guidGenerator.Create(), userName, email)
            {
                Name = string.IsNullOrWhiteSpace(account.Name) ? null : account.Name.Trim(),
                Surname = string.IsNullOrWhiteSpace(account.Surname) ? null : account.Surname.Trim()
            };
            (await _userManager.CreateAsync(user, account.Password)).CheckErrors();
            return user;
        }
    }
}
