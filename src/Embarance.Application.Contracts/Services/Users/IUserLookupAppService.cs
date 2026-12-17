using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Users;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Users;

public interface IUserLookupAppService : IApplicationService
{
    /// <summary>Active users of the current tenant, by name: no e-mail, phone or roles.</summary>
    Task<ListResultDto<UserLookupDto>> GetListAsync(CancellationToken cancellationToken = default);
}
