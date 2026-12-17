using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Embarance.Analysis;

public interface IDocumentAnalysisRepository : IRepository<DocumentAnalysis, Guid>
{
    /// <summary>The newest run of each given version, with its fields.</summary>
    Task<List<DocumentAnalysis>> GetLatestByVersionsAsync(IReadOnlyCollection<Guid> documentVersionIds,
        CancellationToken cancellationToken = default);
}
