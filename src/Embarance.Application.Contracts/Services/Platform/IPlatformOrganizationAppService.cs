using System;
using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Platform;

public interface IPlatformOrganizationAppService : IApplicationService
{
    Task<PagedResultDto<PlatformOrganizationDto>> GetListAsync(PlatformOrganizationListInput input);

    Task<PlatformOrganizationDetailDto> GetAsync(Guid id);
}
