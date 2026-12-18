using System;
using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Embarance.Permissions.Platform;
using Embarance.Services.Platform;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Embarance.Controllers.Platform;

[Authorize(PlatformPermissions.Users)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route($"{EmbaranceRemoteServiceConsts.RoutePrefix}/platform/users")]
public class PlatformUserController : EmbaranceController, IPlatformUserAppService
{
    private readonly IPlatformUserAppService _userAppService;

    public PlatformUserController(IPlatformUserAppService userAppService)
    {
        _userAppService = userAppService;
    }

    [HttpGet]
    public Task<PagedResultDto<PlatformUserDto>> GetListAsync([FromQuery] PlatformUserListInput input) => _userAppService.GetListAsync(input);

    [HttpPost("{id:guid}/disable")]
    [Authorize(PlatformPermissions.UsersManage)]
    public Task DisableAsync(Guid id) => _userAppService.DisableAsync(id);

    [HttpPost("{id:guid}/enable")]
    [Authorize(PlatformPermissions.UsersManage)]
    public Task EnableAsync(Guid id) => _userAppService.EnableAsync(id);
}
