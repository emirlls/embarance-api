using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Users;
using Embarance.Identity;
using Embarance.Permissions.Claims;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;

namespace Embarance.Services.Users;

/// <summary>Every claim user sees who claims and tasks can be assigned to: the organization's active members.</summary>
[Authorize(ClaimPermissions.Default)]
public class UserLookupAppService : EmbaranceAppService, IUserLookupAppService
{
    private readonly IOrganizationMembershipRepository _membershipRepository;
    private readonly IPlatformAccountDirectory _accounts;

    public UserLookupAppService(IOrganizationMembershipRepository membershipRepository, IPlatformAccountDirectory accounts)
    {
        _membershipRepository = membershipRepository;
        _accounts = accounts;
    }

    public async Task<ListResultDto<UserLookupDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        var memberIds = (await _membershipRepository.GetListAsync(m => m.IsActive, cancellationToken: cancellationToken))
            .Select(m => m.UserId)
            .ToList();
        var accounts = await _accounts.GetListAsync(memberIds);
        return new ListResultDto<UserLookupDto>(accounts
            .OrderBy(u => u.UserName)
            .Select(u => new UserLookupDto { Id = u.Id, UserName = u.UserName, Name = u.Name, Surname = u.Surname })
            .ToList());
    }
}
