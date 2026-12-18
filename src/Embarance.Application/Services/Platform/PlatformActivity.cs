using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Claims;
using Embarance.Documents;
using Embarance.Identity;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;

namespace Embarance.Services.Platform;

/// <summary>What happened in each organization, counted in the database across organizations.</summary>
public record OrganizationActivity(int Members, int Claims, int Documents, DateTime? LastActivityAt)
{
    public static readonly OrganizationActivity None = new(0, 0, 0, null);
}

/// <summary>
/// Reads claims, documents and memberships of every organization at once, with the organization filter off. Only the
/// platform admin's services use it; everything it returns is grouped by organization.
/// </summary>
public class PlatformActivity : ITransientDependency
{
    private readonly IRepository<ClaimFile, Guid> _claims;
    private readonly IRepository<ClaimDocument, Guid> _documents;
    private readonly IOrganizationMembershipRepository _memberships;
    private readonly IDataFilter _dataFilter;
    private readonly IAsyncQueryableExecuter _executer;

    public PlatformActivity(
        IRepository<ClaimFile, Guid> claims,
        IRepository<ClaimDocument, Guid> documents,
        IOrganizationMembershipRepository memberships,
        IDataFilter dataFilter,
        IAsyncQueryableExecuter executer)
    {
        _claims = claims;
        _documents = documents;
        _memberships = memberships;
        _dataFilter = dataFilter;
        _executer = executer;
    }

    /// <summary>Organizations without any record are missing from the result; use <see cref="OrganizationActivity.None"/>.</summary>
    public async Task<Dictionary<Guid, OrganizationActivity>> GetByOrganizationAsync()
    {
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var members = ToCounts(await _executer.ToListAsync((await _memberships.GetQueryableAsync())
                .Where(m => m.IsActive).GroupBy(m => m.TenantId).Select(g => new TenantCount(g.Key, g.Count()))));
            var claims = ToCounts(await _executer.ToListAsync((await _claims.GetQueryableAsync())
                .GroupBy(c => c.TenantId).Select(g => new TenantCount(g.Key, g.Count()))));
            var documents = ToCounts(await _executer.ToListAsync((await _documents.GetQueryableAsync())
                .GroupBy(d => d.TenantId).Select(g => new TenantCount(g.Key, g.Count()))));
            var claimChanges = await _executer.ToListAsync((await _claims.GetQueryableAsync()).GroupBy(c => c.TenantId)
                .Select(g => new { g.Key, Latest = g.Max(c => c.LastModificationTime ?? c.CreationTime) }));
            var uploads = await _executer.ToListAsync((await GetVersionsAsync()).GroupBy(v => v.TenantId)
                .Select(g => new { g.Key, Latest = g.Max(v => v.UploadedAt) }));

            var latest = claimChanges.Select(c => (c.Key, c.Latest)).Concat(uploads.Select(u => (u.Key, u.Latest)))
                .Where(x => x.Key.HasValue)
                .GroupBy(x => x.Key!.Value)
                .ToDictionary(g => g.Key, g => (DateTime?)g.Max(x => x.Latest));

            return members.Keys.Concat(claims.Keys).Concat(documents.Keys).Concat(latest.Keys).Distinct()
                .ToDictionary(id => id, id => new OrganizationActivity(
                    members.GetValueOrDefault(id), claims.GetValueOrDefault(id), documents.GetValueOrDefault(id),
                    latest.GetValueOrDefault(id)));
        }
    }

    /// <summary>Uploads per day from <paramref name="from"/> (a day's start) on.</summary>
    public async Task<Dictionary<DateTime, int>> GetUploadsByDayAsync(DateTime from)
    {
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var times = await _executer.ToListAsync((await GetVersionsAsync())
                .Where(v => v.UploadedAt >= from).Select(v => v.UploadedAt));
            return times.GroupBy(t => t.Date).ToDictionary(g => g.Key, g => g.Count());
        }
    }

    /// <summary>Document versions belong to their document; they are read through it.</summary>
    private async Task<IQueryable<DocumentVersion>> GetVersionsAsync()
        => (await _documents.GetQueryableAsync()).SelectMany(d => d.Versions);

    private static Dictionary<Guid, int> ToCounts(List<TenantCount> rows)
        => rows.Where(r => r.TenantId.HasValue).ToDictionary(r => r.TenantId!.Value, r => r.Count);

    private sealed record TenantCount(Guid? TenantId, int Count);
}
