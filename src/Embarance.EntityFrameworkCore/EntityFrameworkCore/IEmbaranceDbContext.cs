using Embarance.Claims;
using Embarance.Constants;
using Embarance.Documents;
using Embarance.Analysis;
using Embarance.Processing;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace Embarance.EntityFrameworkCore;

[ConnectionStringName(DatabaseConstants.ConnectionStringName)]
public interface IEmbaranceDbContext : IEfCoreDbContext
{
    DbSet<ClaimFile> ClaimFiles { get; }
    DbSet<ClaimStatusHistory> ClaimStatusHistory { get; }
    DbSet<ClaimNumberSequence> ClaimNumberSequences { get; }
    DbSet<ClaimDocument> ClaimDocuments { get; }
    DbSet<DocumentVersion> DocumentVersions { get; }
    DbSet<DocumentProcessingJob> DocumentProcessingJobs { get; }
    DbSet<DocumentPage> DocumentPages { get; }
    DbSet<DocumentAnalysis> DocumentAnalyses { get; }
    DbSet<ExtractedField> ExtractedFields { get; }
}
