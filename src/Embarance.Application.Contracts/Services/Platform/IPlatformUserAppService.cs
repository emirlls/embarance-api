using System;
using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Platform;

public interface IPlatformUserAppService : IApplicationService
{
    Task<PagedResultDto<PlatformUserDto>> GetListAsync(PlatformUserListInput input);

    /// <summary>The account can no longer sign in; its memberships stay.</summary>
    Task DisableAsync(Guid id);

    Task EnableAsync(Guid id);
}
