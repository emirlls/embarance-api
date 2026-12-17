using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Reviews;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Reviews;

public interface IClaimTaskAppService : IApplicationService
{
    Task<ListResultDto<ClaimTaskDto>> GetListAsync(Guid claimId, CancellationToken cancellationToken = default);

    /// <summary>The current user's tasks, due soonest first.</summary>
    Task<PagedResultDto<ClaimTaskDto>> GetMyListAsync(GetMyTasksInput input, CancellationToken cancellationToken = default);

    Task<ClaimTaskDto> CreateAsync(Guid claimId, CreateClaimTaskDto input, CancellationToken cancellationToken = default);
    Task<ClaimTaskDto> UpdateAsync(Guid id, UpdateClaimTaskDto input, CancellationToken cancellationToken = default);
    Task<ClaimTaskDto> CompleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ClaimTaskDto> CancelAsync(Guid id, CancellationToken cancellationToken = default);
}
