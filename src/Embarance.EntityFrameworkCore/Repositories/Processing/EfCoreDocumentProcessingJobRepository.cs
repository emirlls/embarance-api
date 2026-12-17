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

    public async Task<List<DocumentVersionReference>> GetVersionsWithoutAnalysisAsync(int maxCount,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var jobs = await GetQueryableAsync();
        var rows = await (
                from document in dbContext.ClaimDocuments
                where document.Status == DocumentStatus.Processed || document.Status == DocumentStatus.NeedsReview
                join version in dbContext.DocumentVersions
                    on new { DocumentId = document.Id, Number = document.CurrentVersionNumber }
                    equals new { DocumentId = version.ClaimDocumentId, Number = version.VersionNumber }
                where dbContext.DocumentPages.Any(p => p.DocumentVersionId == version.Id)
                      && !dbContext.DocumentAnalyses.Any(a => a.DocumentVersionId == version.Id)
                      && !jobs.Any(j => j.DocumentVersionId == version.Id && j.Stage == ProcessingStage.Analysis)
                orderby document.CreationTime
                select new { document.TenantId, DocumentId = document.Id, VersionId = version.Id })
            .Take(maxCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
        return rows.Select(r => new DocumentVersionReference(r.TenantId!.Value, r.DocumentId, r.VersionId)).ToList();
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
