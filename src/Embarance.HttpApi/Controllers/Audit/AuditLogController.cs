using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Dtos.Audit;
using Embarance.Permissions.AuditLogs;
using Embarance.Services.Audit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Embarance.Controllers.Audit;

[Authorize(AuditLogPermissions.Default)]
[RemoteService(Name = EmbaranceRemoteServiceConsts.RemoteServiceName)]
[Area(EmbaranceRemoteServiceConsts.ModuleName)]
[Route(EmbaranceRemoteServiceConsts.RoutePrefix)]
public class AuditLogController : EmbaranceController, IAuditLogAppService
{
    private readonly IAuditLogAppService _auditLogAppService;

    public AuditLogController(IAuditLogAppService auditLogAppService)
    {
        _auditLogAppService = auditLogAppService;
    }

    [HttpGet("audit-logs")]
    public Task<PagedResultDto<AuditLogDto>> GetListAsync([FromQuery] AuditLogListInput input, CancellationToken cancellationToken = default)
        => _auditLogAppService.GetListAsync(input, cancellationToken);

    [HttpGet("claims/{claimId:guid}/audit")]
    public Task<ListResultDto<EntityChangeDto>> GetClaimChangesAsync(Guid claimId, CancellationToken cancellationToken = default)
        => _auditLogAppService.GetClaimChangesAsync(claimId, cancellationToken);
}
