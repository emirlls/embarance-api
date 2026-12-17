using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Embarance.EntityFrameworkCore;
using Embarance.Reports;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.Repositories.Reports;

/// <summary>Plain projections, no entities: the tenant filter of the context applies to every query.</summary>
public class EfCorePilotDataReader : IPilotDataReader, ITransientDependency
{
    private readonly IDbContextProvider<IEmbaranceDbContext> _dbContextProvider;

    public EfCorePilotDataReader(IDbContextProvider<IEmbaranceDbContext> dbContextProvider)
    {
        _dbContextProvider = dbContextProvider;
    }

    public async Task<PilotDataset> ReadAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();
        var versions = db.DocumentVersions.Where(v => v.UploadedAt >= from && v.UploadedAt < to);
        var versionIds = versions.Select(v => v.Id);

        var versionRows = await versions
            .Select(v => new PilotVersionRow(v.Id, v.UploadedAt))
            .ToListAsync(cancellationToken);
        var jobs = await db.DocumentProcessingJobs
            .Where(j => versionIds.Contains(j.DocumentVersionId))
            .Select(j => new PilotJobRow(j.DocumentVersionId, j.Stage, j.Status, j.AttemptCount, j.LastErrorCode, j.CompletedAt))
            .ToListAsync(cancellationToken);
        var modelFields = await db.ExtractedFields
            .Join(db.DocumentAnalyses, f => f.DocumentAnalysisId, a => a.Id, (f, a) => new { a.DocumentVersionId, f.Key })
            .Where(x => versionIds.Contains(x.DocumentVersionId))
            .Select(x => new PilotModelFieldRow(x.DocumentVersionId, x.Key))
            .ToListAsync(cancellationToken);
        var decisions = await db.FieldDecisions
            .Where(d => versionIds.Contains(d.DocumentVersionId))
            .Select(d => new PilotDecisionRow(d.DocumentVersionId, d.FieldKey, d.Kind, d.DecidedAt))
            .ToListAsync(cancellationToken);
        var findings = await db.ClaimFindings
            .Where(f => f.DetectedAt >= from && f.DetectedAt < to)
            .Select(f => f.ReviewStatus)
            .ToListAsync(cancellationToken);
        var reviews = await db.ClaimDocuments
            .Where(d => d.ReviewCompletedAt >= from && d.ReviewCompletedAt < to)
            .Select(d => new PilotReviewRow(d.ReviewCompletedByUserId, d.ReviewCompletedAt!.Value))
            .ToListAsync(cancellationToken);

        return new PilotDataset(versionRows, jobs, modelFields, decisions, findings, reviews);
    }
}
