using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Claims;
using Embarance.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Claims;

public class EfCoreClaimFileRepository : EfCoreRepository<IEmbaranceDbContext, ClaimFile, Guid>, IClaimFileRepository
{
    private const string DefaultSorting = $"{nameof(ClaimFile.CreationTime)} desc";

    public EfCoreClaimFileRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<List<ClaimFile>> GetPagedListAsync(ClaimFileFilter filter, string? sorting, int skipCount,
        int maxResultCount, CancellationToken cancellationToken = default)
    {
        return await (await ApplyFilterAsync(filter))
            .OrderBy(string.IsNullOrWhiteSpace(sorting) ? DefaultSorting : sorting)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> GetCountAsync(ClaimFileFilter filter, CancellationToken cancellationToken = default)
    {
        return await (await ApplyFilterAsync(filter)).LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<ClaimFile?> FindWithHistoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Include(x => x.StatusHistory)
            .FirstOrDefaultAsync(x => x.Id == id, GetCancellationToken(cancellationToken));
    }

    private async Task<IQueryable<ClaimFile>> ApplyFilterAsync(ClaimFileFilter filter)
    {
        var query = await GetQueryableAsync();

        if (!string.IsNullOrWhiteSpace(filter.Text))
        {
            var text = filter.Text.Trim().ToLower();
            var plate = new string(text.Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray()).ToUpperInvariant();
            query = query.Where(x =>
                x.ClaimNumber.ToLower().Contains(text)
                || (x.ExternalReference != null && x.ExternalReference.ToLower().Contains(text))
                || (x.PolicyNumber != null && x.PolicyNumber.ToLower().Contains(text))
                || (x.InsuredName != null && x.InsuredName.ToLower().Contains(text))
                || (x.PlateNumber != null && x.PlateNumber.Contains(plate)));
        }

        return query
            .WhereIf(filter.Status.HasValue, x => x.Status == filter.Status)
            .WhereIf(filter.Priority.HasValue, x => x.Priority == filter.Priority)
            .WhereIf(filter.AssignedUserId.HasValue, x => x.AssignedUserId == filter.AssignedUserId)
            .WhereIf(filter.VisibleToUserId.HasValue, x => x.AssignedUserId == filter.VisibleToUserId);
    }
}
