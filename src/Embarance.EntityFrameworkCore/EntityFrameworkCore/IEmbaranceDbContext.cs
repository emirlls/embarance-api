using Embarance.Claims;
using Embarance.Constants;
using Embarance.Documents;
using Embarance.Findings;
using Embarance.Analysis;
using Embarance.Processing;
using Embarance.Identity;
using Embarance.Reviews;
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
    DbSet<ClaimFinding> ClaimFindings { get; }
    DbSet<ClaimAnalysis> ClaimAnalyses { get; }
    DbSet<ClaimRequirementSet> ClaimRequirementSets { get; }
    DbSet<FieldDecision> FieldDecisions { get; }
    DbSet<ClaimNote> ClaimNotes { get; }
    DbSet<ClaimTask> ClaimTasks { get; }
    DbSet<OrganizationMembership> OrganizationMemberships { get; }
}
