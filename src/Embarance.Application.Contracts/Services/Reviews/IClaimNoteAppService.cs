using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Reviews;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Reviews;

public interface IClaimNoteAppService : IApplicationService
{
    Task<ListResultDto<ClaimNoteDto>> GetListAsync(Guid claimId, CancellationToken cancellationToken = default);
    Task<ClaimNoteDto> CreateAsync(Guid claimId, CreateClaimNoteDto input, CancellationToken cancellationToken = default);

    /// <summary>Only the author may delete a note; it is kept, hidden.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
