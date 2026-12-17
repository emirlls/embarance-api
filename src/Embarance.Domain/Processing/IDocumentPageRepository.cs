using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Processing;

public interface IDocumentPageRepository : IRepository<DocumentPage, Guid>
{
    /// <summary>The pages of a version in page order.</summary>
    Task<List<DocumentPage>> GetListByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default);

    Task<bool> AnyForVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default);

    Task DeleteByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default);
}
