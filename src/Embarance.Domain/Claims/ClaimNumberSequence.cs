using System;
using Embarance.Constants;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Embarance.Claims;

/// <summary>
/// Hands out the claim numbers of one tenant and year. The concurrency stamp makes two requests that read the same
/// value fail instead of issuing the same number twice.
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
        return $"{ClaimConstants.NumberPrefix}-{Year}-{LastValue:D6}";
    }
}
