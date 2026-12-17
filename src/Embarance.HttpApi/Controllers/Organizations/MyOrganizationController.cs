using System.Collections.Generic;
using System.Threading.Tasks;
using Embarance.Dtos.Organizations;
using Embarance.Services.Organizations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace Embarance.Controllers.Organizations;

/// <summary>Any signed-in account; the client calls it without an organization header.</summary>
[Authorize]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route($"{EmbaranceRemoteServiceConsts.RoutePrefix}/my-organizations")]
public class MyOrganizationController : EmbaranceController, IMyOrganizationAppService
{
    private readonly IMyOrganizationAppService _organizationAppService;

    public MyOrganizationController(IMyOrganizationAppService organizationAppService)
    {
        _organizationAppService = organizationAppService;
    }

    [HttpGet]
    public Task<List<MyOrganizationDto>> GetListAsync() => _organizationAppService.GetListAsync();

    [HttpPost]
    public Task<MyOrganizationDto> CreateAsync(MyOrganizationCreateDto input) => _organizationAppService.CreateAsync(input);
}
