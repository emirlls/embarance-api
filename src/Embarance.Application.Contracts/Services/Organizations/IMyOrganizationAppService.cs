using System.Collections.Generic;
using System.Threading.Tasks;
using Embarance.Dtos.Organizations;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Organizations;

/// <summary>The signed-in account's organizations, to choose one after signing in or to open another.</summary>
public interface IMyOrganizationAppService : IApplicationService
{
    Task<List<MyOrganizationDto>> GetListAsync();

    /// <summary>Opens an organization with the account as its administrator, while sign-up is open.</summary>
    Task<MyOrganizationDto> CreateAsync(MyOrganizationCreateDto input);
}
