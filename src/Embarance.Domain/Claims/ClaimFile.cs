using System;
using System.Collections.Generic;
using Embarance.Common;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Embarance.Claims;

/// <summary>
/// A traffic or motor own-damage claim file of one tenant. Its status only changes through
/// <see cref="ChangeStatus"/>, which validates the transition and appends to the status history.
/// </summary>
public class ClaimFile : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public string ClaimNumber { get; private set; } = default!;
    public string? ExternalReference { get; private set; }
    public string? PolicyNumber { get; private set; }
    public string? InsuredName { get; private set; }
    public string? PlateNumber { get; private set; }
    public DateTime? IncidentDate { get; private set; }
    public string? IncidentLocation { get; private set; }
    public string? Description { get; private set; }
    public ClaimPriority Priority { get; private set; }
    public DateTime? SlaDueAt { get; private set; }
    public ClaimStatus Status { get; private set; }
    public Guid? AssignedUserId { get; private set; }

    private readonly List<ClaimStatusHistory> _statusHistory = [];
    public IReadOnlyCollection<ClaimStatusHistory> StatusHistory => _statusHistory;

    protected ClaimFile()
    {
    }

    internal ClaimFile(Guid id, Guid tenantId, string claimNumber, ClaimDetails details, ClaimPriority priority,
        DateTime? slaDueAt, Guid? createdByUserId, DateTime now) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        ClaimNumber = Check.NotNullOrWhiteSpace(claimNumber, nameof(claimNumber), ClaimConstants.NumberMaxLength);
        ApplyDetails(details);
        SetPriorityCore(priority, slaDueAt);
        Status = ClaimStatus.Draft;
        _statusHistory.Add(new ClaimStatusHistory(TenantId, Id, null, Status, createdByUserId, null, now));
    }

    public bool IsClosed => ClaimStatusTransitionPolicy.IsClosed(Status);

    public void UpdateDetails(ClaimDetails details)
    {
        EnsureOpen();
        ApplyDetails(details);
    }

    public void SetPriority(ClaimPriority priority, DateTime? slaDueAt)
    {
        EnsureOpen();
        SetPriorityCore(priority, slaDueAt);
    }

    /// <param name="userId">The user that should work on the claim, or <c>null</c> to return it to the queue.</param>
    public void Assign(Guid? userId)
    {
        EnsureOpen();
        AssignedUserId = userId;
    }

    public void ChangeStatus(ClaimStatus to, Guid? changedByUserId, string? note, DateTime now)
    {
        ClaimStatusTransitionPolicy.EnsureCanTransition(Status, to);

        var history = new ClaimStatusHistory(TenantId, Id, Status, to, changedByUserId, note, now);
        Status = to;
        _statusHistory.Add(history);
    }

    public void EnsureOpen()
    {
        if (IsClosed)
        {
            throw new BusinessException(ExceptionCodes.Claim.Closed);
        }
    }

    private void ApplyDetails(ClaimDetails details)
    {
        Check.NotNull(details, nameof(details));

        ExternalReference = TextNormalizer.Optional(details.ExternalReference, nameof(details.ExternalReference), ClaimConstants.ExternalReferenceMaxLength);
        PolicyNumber = TextNormalizer.Optional(details.PolicyNumber, nameof(details.PolicyNumber), ClaimConstants.PolicyNumberMaxLength);
        InsuredName = TextNormalizer.Optional(details.InsuredName, nameof(details.InsuredName), ClaimConstants.InsuredNameMaxLength);
        PlateNumber = TextNormalizer.PlateNumber(details.PlateNumber, nameof(details.PlateNumber), ClaimConstants.PlateNumberMaxLength);
        IncidentDate = TextNormalizer.Utc(details.IncidentDate);
        IncidentLocation = TextNormalizer.Optional(details.IncidentLocation, nameof(details.IncidentLocation), ClaimConstants.IncidentLocationMaxLength);
        Description = TextNormalizer.Optional(details.Description, nameof(details.Description), ClaimConstants.DescriptionMaxLength);
    }

    private void SetPriorityCore(ClaimPriority priority, DateTime? slaDueAt)
    {
        Priority = priority;
        SlaDueAt = TextNormalizer.Utc(slaDueAt);
    }
}
