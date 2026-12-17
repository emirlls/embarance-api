using System;
using Embarance.Constants;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Embarance.Reviews;

/// <summary>A note a person wrote on a claim. It is never edited; its author may delete it (kept, soft deleted).</summary>
public class ClaimNote : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ClaimFileId { get; private set; }
    public string Text { get; private set; } = default!;

    protected ClaimNote()
    {
    }

    internal ClaimNote(Guid id, Guid tenantId, Guid claimFileId, string text) : base(id)
    {
        TenantId = tenantId;
        ClaimFileId = claimFileId;
        Text = Check.Length(Check.NotNullOrWhiteSpace(text, nameof(text)).Trim(), nameof(text), ReviewConstants.NoteTextMaxLength)!;
    }

    public void EnsureAuthor(Guid? userId)
    {
        if (userId is null || CreatorId != userId)
        {
            throw new BusinessException(ExceptionCodes.Note.NotAuthor);
        }
    }
}
