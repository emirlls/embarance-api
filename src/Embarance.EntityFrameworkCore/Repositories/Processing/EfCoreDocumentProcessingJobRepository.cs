using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.EntityFrameworkCore;
using Embarance.Enums;
using Embarance.Processing;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Processing;

public class EfCoreDocumentProcessingJobRepository
    : EfCoreRepository<IEmbaranceDbContext, DocumentProcessingJob, Guid>, IDocumentProcessingJobRepository
{
    public EfCoreDocumentProcessingJobRepository(IDbContextProvider<IEmbaranceDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<List<DocumentProcessingJob>> GetDueAsync(DateTime now, int maxCount, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => (x.Status == ProcessingJobStatus.Pending && x.NextAttemptAt <= now)
                        || (x.Status == ProcessingJobStatus.Running && x.LeaseExpiresAt <= now))
            .OrderBy(x => x.NextAttemptAt)
            .Take(maxCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<bool> AnyForVersionAsync(Guid documentVersionId, ProcessingStage stage, CancellationToken cancellationToken = default)
        => await (await GetQueryableAsync()).AnyAsync(x => x.DocumentVersionId == documentVersionId && x.Stage == stage,
            GetCancellationToken(cancellationToken));

    public async Task<DocumentProcessingJob?> FindActiveByDocumentAsync(Guid claimDocumentId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(x => x.ClaimDocumentId == claimDocumentId
                        && (x.Status == ProcessingJobStatus.Pending || x.Status == ProcessingJobStatus.Running))
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<Dictionary<Guid, DocumentProcessingJob>> GetLatestByDocumentsAsync(
        IReadOnlyCollection<Guid> claimDocumentIds, CancellationToken cancellationToken = default)
    {
        if (claimDocumentIds.Count == 0)
        {
            return [];
        }

        // A document has a handful of jobs (one per version and reprocess), so the newest is picked in memory.
        var jobs = await (await GetQueryableAsync())
            .Where(x => claimDocumentIds.Contains(x.ClaimDocumentId))
            .ToListAsync(GetCancellationToken(cancellationToken));
        return jobs
            .GroupBy(x => x.ClaimDocumentId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreationTime).ThenByDescending(x => x.Stage).First());
    }
}
