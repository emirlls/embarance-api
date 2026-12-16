using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.Identity;

namespace Embarance.Claims;

/// <summary>Creates claim files with the tenant's next claim number and validates assignments.</summary>
public class ClaimFileManager : DomainService
{
    private readonly IClaimFileRepository _claimFileRepository;
    private readonly IClaimNumberSequenceRepository _sequenceRepository;
    private readonly IIdentityUserRepository _userRepository;

    public ClaimFileManager(
        IClaimFileRepository claimFileRepository,
        IClaimNumberSequenceRepository sequenceRepository,
        IIdentityUserRepository userRepository
    )
    {
        _claimFileRepository = claimFileRepository;
        _sequenceRepository = sequenceRepository;
        _userRepository = userRepository;
    }

    public async Task<ClaimFile> CreateAsync(ClaimDetails details, ClaimPriority priority, DateTime? slaDueAt,
        Guid? createdByUserId, CancellationToken cancellationToken = default)
    {
        var tenantId = CurrentTenant.Id ?? throw new BusinessException(ExceptionCodes.Tenant.Required);
        var now = Clock.Now;
        var claimNumber = await NextClaimNumberAsync(tenantId, now.Year, cancellationToken);

        var claim = new ClaimFile(GuidGenerator.Create(), tenantId, claimNumber, details, priority, slaDueAt, createdByUserId, now);
        return await _claimFileRepository.InsertAsync(claim, cancellationToken: cancellationToken);
    }

    /// <summary>Assigns the claim to an active user of the same tenant, or returns it to the queue with <c>null</c>.</summary>
    public async Task AssignAsync(ClaimFile claim, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (userId.HasValue)
        {
            var user = await _userRepository.FindAsync(userId.Value, includeDetails: false, cancellationToken);
            if (user is null || !user.IsActive || user.TenantId != claim.TenantId)
            {
                throw new BusinessException(ExceptionCodes.Claim.AssigneeNotFound);
            }
        }

        claim.Assign(userId);
    }

    private async Task<string> NextClaimNumberAsync(Guid tenantId, int year, CancellationToken cancellationToken)
    {
        var sequence = await _sequenceRepository.FindByYearAsync(year, cancellationToken);
        if (sequence is null)
        {
            sequence = new ClaimNumberSequence(GuidGenerator.Create(), tenantId, year);
            var number = sequence.Next();
            await _sequenceRepository.InsertAsync(sequence, autoSave: true, cancellationToken);
            return number;
        }

        var next = sequence.Next();
        await _sequenceRepository.UpdateAsync(sequence, autoSave: true, cancellationToken);
        return next;
    }
}
