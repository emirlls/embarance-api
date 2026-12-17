using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Platform;

/// <summary>Public: a visitor opens an organization and becomes its administrator.</summary>
public interface IOrganizationSignUpAppService : IApplicationService
{
    Task<SignUpStatusDto> GetStatusAsync();

    Task<OrganizationSignUpResultDto> RegisterAsync(OrganizationSignUpDto input);
}
