using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Users;
using Embarance.Permissions.Claims;
using Embarance.Services.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Embarance.Controllers.Users;

[Authorize(ClaimPermissions.Default)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route(EmbaranceRemoteServiceConsts.RoutePrefix)]
public class UserLookupController : EmbaranceController, IUserLookupAppService
{
    private readonly IUserLookupAppService _lookupAppService;

    public UserLookupController(IUserLookupAppService lookupAppService)
    {
        _lookupAppService = lookupAppService;
    }

    [HttpGet("users/lookup")]
    public Task<ListResultDto<UserLookupDto>> GetListAsync(CancellationToken cancellationToken = default)
        => _lookupAppService.GetListAsync(cancellationToken);
}
