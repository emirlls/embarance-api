using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Users;
using Embarance.Permissions.Claims;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Identity;

namespace Embarance.Services.Users;

/// <summary>Every claim user sees who claims and tasks are assigned to; user management stays with the tenant admin.</summary>
[Authorize(ClaimPermissions.Default)]
public class UserLookupAppService : EmbaranceAppService, IUserLookupAppService
{
    private const int MaxUsers = 1000;

    private readonly IIdentityUserRepository _userRepository;

    public UserLookupAppService(IIdentityUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<ListResultDto<UserLookupDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.GetListAsync(sorting: nameof(IdentityUser.UserName), maxResultCount: MaxUsers,
            cancellationToken: cancellationToken);
        return new ListResultDto<UserLookupDto>(users
            .Where(u => u.IsActive && u.TenantId == CurrentTenant.Id)
            .Select(u => new UserLookupDto { Id = u.Id, UserName = u.UserName, Name = u.Name, Surname = u.Surname })
            .ToList());
    }
}
