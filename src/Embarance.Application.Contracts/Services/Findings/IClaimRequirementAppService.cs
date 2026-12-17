using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Findings;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Findings;

public interface IClaimRequirementAppService : IApplicationService
{
    Task<ClaimRequirementSetDto> GetAsync(CancellationToken cancellationToken = default);
    Task<ClaimRequirementSetDto> UpdateAsync(UpdateClaimRequirementSetDto input, CancellationToken cancellationToken = default);
}
