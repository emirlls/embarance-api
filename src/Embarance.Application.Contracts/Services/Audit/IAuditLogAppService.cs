using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Audit;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Embarance.Services.Audit;

public interface IAuditLogAppService : IApplicationService
{
    Task<PagedResultDto<AuditLogDto>> GetListAsync(AuditLogListInput input, CancellationToken cancellationToken = default);

    /// <summary>Changes to a claim and its documents, newest first.</summary>
    Task<ListResultDto<EntityChangeDto>> GetClaimChangesAsync(Guid claimId, CancellationToken cancellationToken = default);
}
