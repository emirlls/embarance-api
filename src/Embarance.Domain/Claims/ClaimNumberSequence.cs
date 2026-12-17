using System;
using Embarance.Constants;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Embarance.Claims;

/// <summary>
/// The last claim number handed out in one tenant and year. Values are taken atomically in the database
/// (<see cref="IClaimNumberSequenceRepository.TakeNextValueAsync"/>), so concurrent requests never share a number.
/// </summary>
public class ClaimNumberSequence : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public int Year { get; private set; }
    public int LastValue { get; private set; }

    protected ClaimNumberSequence()
    {
    }

    internal ClaimNumberSequence(Guid id, Guid tenantId, int year) : base(id)
    {
        TenantId = tenantId;
        Year = year;
    }

    /// <returns>The next claim number, e.g. <c>CLM-2026-000001</c>.</returns>
    internal string Next()
    {
        LastValue++;
        return Format(Year, LastValue);
    }

    /// <returns>The claim number for a sequence value, e.g. <c>CLM-2026-000001</c>.</returns>
    public static string Format(int year, int value) => $"{ClaimConstants.NumberPrefix}-{year}-{value:D6}";
}
