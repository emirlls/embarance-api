using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Embarance.Services.Platform;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace Embarance.Controllers.Platform;

/// <summary>Public, and rate limited per client address (see RequestProtection).</summary>
[AllowAnonymous]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route($"{EmbaranceRemoteServiceConsts.RoutePrefix}/organization-sign-up")]
public class OrganizationSignUpController : EmbaranceController, IOrganizationSignUpAppService
{
    private readonly IOrganizationSignUpAppService _signUpAppService;

    public OrganizationSignUpController(IOrganizationSignUpAppService signUpAppService)
    {
        _signUpAppService = signUpAppService;
    }

    [HttpGet("status")]
    public Task<SignUpStatusDto> GetStatusAsync() => _signUpAppService.GetStatusAsync();

    [HttpPost]
    public Task<OrganizationSignUpResultDto> RegisterAsync(OrganizationSignUpDto input) => _signUpAppService.RegisterAsync(input);
}
