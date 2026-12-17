using System;
using Embarance.Constants;
using Embarance.Common;
using Embarance.Enums;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Embarance.Claims;

/// <summary>One status change of a claim file: who moved it, when, from where to where and why.</summary>
public class ClaimStatusHistory : Entity<long>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ClaimFileId { get; private set; }
    public ClaimStatus? FromStatus { get; private set; }
    public ClaimStatus ToStatus { get; private set; }
    public Guid? ChangedByUserId { get; private set; }
    public string? Note { get; private set; }
    public DateTime ChangedAt { get; private set; }

    protected ClaimStatusHistory()
    {
    }

    internal ClaimStatusHistory(Guid? tenantId, Guid claimFileId, ClaimStatus? fromStatus, ClaimStatus toStatus,
        Guid? changedByUserId, string? note, DateTime changedAt)
    {
        TenantId = tenantId;
        ClaimFileId = claimFileId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedByUserId = changedByUserId;
        Note = TextNormalizer.Optional(note, nameof(note), ClaimConstants.StatusNoteMaxLength);
        ChangedAt = changedAt;
    }
}
