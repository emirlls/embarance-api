using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Claims;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Claims;

public interface IClaimFileAppService : IApplicationService
{
    Task<PagedResultDto<ClaimFileDto>> GetListAsync(ClaimFileListInput input, CancellationToken cancellationToken = default);
    Task<ClaimFileDetailDto> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ClaimFileDetailDto> CreateAsync(CreateClaimFileDto input, CancellationToken cancellationToken = default);
    Task<ClaimFileDetailDto> UpdateAsync(Guid id, UpdateClaimFileDto input, CancellationToken cancellationToken = default);
    Task<ClaimFileDetailDto> AssignAsync(Guid id, AssignClaimFileDto input, CancellationToken cancellationToken = default);
    Task<ClaimFileDetailDto> ChangeStatusAsync(Guid id, ChangeClaimStatusDto input, CancellationToken cancellationToken = default);

    /// <summary>Status changes of the claim, oldest first.</summary>
    Task<ListResultDto<ClaimStatusHistoryDto>> GetTimelineAsync(Guid id, CancellationToken cancellationToken = default);
}
