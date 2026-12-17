using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Access;
using Embarance.Claims;
using Embarance.Documents;
using Embarance.Dtos.Audit;
using Embarance.Mappings;
using Embarance.Permissions.AuditLogs;
using Embarance.Permissions.Documents;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AuditLogging;

namespace Embarance.Services.Audit;

/// <summary>Reads the tenant's audit trail (the tenant filter of the audit store applies). Personal data is masked.</summary>
[Authorize(AuditLogPermissions.Default)]
public class AuditLogAppService : EmbaranceAppService, IAuditLogAppService
{
    /// <summary>Claim and document properties that hold personal or case data.</summary>
    private static readonly HashSet<string> PersonalProperties =
    [
        nameof(ClaimFile.InsuredName), nameof(ClaimFile.PlateNumber), nameof(ClaimFile.PolicyNumber),
        nameof(ClaimFile.ExternalReference), nameof(ClaimFile.Description), nameof(ClaimFile.IncidentLocation),
        nameof(DocumentVersion.FileName)
    ];

    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ClaimAccessGuard _accessGuard;
    private readonly IClaimDocumentRepository _documentRepository;

    public AuditLogAppService(IAuditLogRepository auditLogRepository, ClaimAccessGuard accessGuard,
        IClaimDocumentRepository documentRepository)
    {
        _auditLogRepository = auditLogRepository;
        _accessGuard = accessGuard;
        _documentRepository = documentRepository;
    }

    public async Task<PagedResultDto<AuditLogDto>> GetListAsync(AuditLogListInput input, CancellationToken cancellationToken = default)
    {
        var status = (HttpStatusCode?)input.HttpStatusCode;
        var total = await _auditLogRepository.GetCountAsync(input.StartTime, input.EndTime, input.HttpMethod, input.Url,
            userName: input.UserName, hasException: input.HasException, httpStatusCode: status, cancellationToken: cancellationToken);
        var logs = await _auditLogRepository.GetListAsync($"{nameof(AuditLog.ExecutionTime)} desc", input.MaxResultCount,
            input.SkipCount, input.StartTime, input.EndTime, input.HttpMethod, input.Url, userName: input.UserName,
            hasException: input.HasException, httpStatusCode: status, cancellationToken: cancellationToken);

        return new PagedResultDto<AuditLogDto>(total, logs.Select(log => new AuditLogDto
        {
            Id = log.Id,
            ExecutionTime = log.ExecutionTime,
            ExecutionDuration = log.ExecutionDuration,
            UserName = log.UserName,
            HttpMethod = log.HttpMethod,
            Url = log.Url is null ? null : SensitiveText.MaskNationalIds(log.Url),
            HttpStatusCode = log.HttpStatusCode,
            ClientIpAddress = log.ClientIpAddress,
            HasException = !string.IsNullOrEmpty(log.Exceptions)
        }).ToList());
    }

    public async Task<ListResultDto<EntityChangeDto>> GetClaimChangesAsync(Guid claimId, CancellationToken cancellationToken = default)
    {
        var claim = await _accessGuard.GetClaimAsync(claimId, cancellationToken);
        var documents = await _documentRepository.GetListByClaimAsync(claim.Id, cancellationToken);
        var entities = new List<(string Id, string Type)> { (claim.Id.ToString(), typeof(ClaimFile).FullName!) };
        entities.AddRange(documents.Select(d => (d.Id.ToString(), typeof(ClaimDocument).FullName!)));
        entities.AddRange(documents.SelectMany(d => d.Versions).Select(v => (v.Id.ToString(), typeof(DocumentVersion).FullName!)));

        var canViewSensitiveData = await AuthorizationService.IsGrantedAsync(DocumentPermissions.ViewSensitiveData);
        var changes = new List<EntityChangeWithUsername>();
        foreach (var (id, type) in entities)
        {
            changes.AddRange(await _auditLogRepository.GetEntityChangesWithUsernameAsync(id, type, cancellationToken));
        }

        return new ListResultDto<EntityChangeDto>(changes
            .OrderByDescending(c => c.EntityChange.ChangeTime)
            .Select(c => new EntityChangeDto
            {
                Id = c.EntityChange.Id,
                ChangeTime = c.EntityChange.ChangeTime,
                ChangeType = c.EntityChange.ChangeType.ToString(),
                EntityType = c.EntityChange.EntityTypeFullName.Split('.').Last(),
                EntityId = c.EntityChange.EntityId,
                UserName = c.UserName,
                PropertyChanges = c.EntityChange.PropertyChanges.Select(p => new PropertyChangeDto
                {
                    PropertyName = p.PropertyName,
                    OriginalValue = Shown(p.PropertyName, p.OriginalValue, canViewSensitiveData),
                    NewValue = Shown(p.PropertyName, p.NewValue, canViewSensitiveData)
                }).ToList()
            }).ToList());
    }

    private static string? Shown(string property, string? value, bool canViewSensitiveData)
    {
        if (value is null)
        {
            return null;
        }

        return !canViewSensitiveData && PersonalProperties.Contains(property)
            ? SensitiveText.Mask(value)
            : SensitiveText.MaskNationalIds(value);
    }
}
