using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.EntityFrameworkCore;
using Embarance.Enums;
using Embarance.Identity;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Embarance.Repositories.Identity;

public class EfCoreOrganizationMembershipRepository
    : EfCoreRepository<IEmbaranceDbContext, OrganizationMembership, Guid>, IOrganizationMembershipRepository
{
    public EfCoreOrganizationMembershipRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<OrganizationMembership?> FindByUserAsync(Guid userId, CancellationToken cancellationToken = default)
        => await (await GetQueryableAsync()).FirstOrDefaultAsync(x => x.UserId == userId, GetCancellationToken(cancellationToken));

    public async Task<bool> IsActiveMemberAsync(Guid userId, CancellationToken cancellationToken = default)
        => await (await GetQueryableAsync()).AnyAsync(x => x.UserId == userId && x.IsActive, GetCancellationToken(cancellationToken));

    public async Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default)
        => await (await GetQueryableAsync()).CountAsync(x => x.IsActive && x.Role == EmbaranceRole.TenantAdmin,
            GetCancellationToken(cancellationToken));

    public async Task<List<OrganizationMembership>> GetActiveOfUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync()).Where(x => x.UserId == userId && x.IsActive)
                .ToListAsync(GetCancellationToken(cancellationToken));
        }
    }

    public async Task<List<OrganizationMembership>> GetAllActiveAsync(CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync()).Where(x => x.IsActive).ToListAsync(GetCancellationToken(cancellationToken));
        }
    }
}
