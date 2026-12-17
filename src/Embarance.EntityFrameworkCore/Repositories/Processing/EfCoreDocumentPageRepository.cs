using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.EntityFrameworkCore;
using Embarance.Processing;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Processing;

public class EfCoreDocumentPageRepository : EfCoreRepository<IEmbaranceDbContext, DocumentPage, Guid>, IDocumentPageRepository
{
    public EfCoreDocumentPageRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<List<DocumentPage>> GetListByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.DocumentVersionId == documentVersionId)
            .OrderBy(x => x.PageNumber)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task DeleteByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default)
    {
        var pages = await (await GetQueryableAsync())
            .Where(x => x.DocumentVersionId == documentVersionId)
            .ToListAsync(GetCancellationToken(cancellationToken));
        await DeleteManyAsync(pages, autoSave: true, GetCancellationToken(cancellationToken));
    }

    public async Task<bool> AnyForVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default)
        => await (await GetQueryableAsync()).AnyAsync(x => x.DocumentVersionId == documentVersionId, GetCancellationToken(cancellationToken));

}
