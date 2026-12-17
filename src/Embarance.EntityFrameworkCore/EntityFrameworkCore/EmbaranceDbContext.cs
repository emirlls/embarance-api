using Embarance.Extensions;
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
using Volo.Abp.EntityFrameworkCore.DistributedEvents;

namespace Embarance.EntityFrameworkCore;

/// <summary>
/// The module's own context (used by tests). At runtime the host context replaces it so that every table, the
/// event outbox and the inbox share one connection and one transaction.
/// </summary>
[ConnectionStringName(DatabaseConstants.ConnectionStringName)]
public class EmbaranceDbContext : AbpDbContext<EmbaranceDbContext>, IEmbaranceDbContext, IHasEventOutbox, IHasEventInbox
{
    public DbSet<ClaimFile> ClaimFiles { get; set; } = default!;
    public DbSet<ClaimStatusHistory> ClaimStatusHistory { get; set; } = default!;
    public DbSet<ClaimNumberSequence> ClaimNumberSequences { get; set; } = default!;
    public DbSet<ClaimDocument> ClaimDocuments { get; set; } = default!;
    public DbSet<DocumentVersion> DocumentVersions { get; set; } = default!;
    public DbSet<DocumentProcessingJob> DocumentProcessingJobs { get; set; } = default!;
    public DbSet<DocumentPage> DocumentPages { get; set; } = default!;
    public DbSet<DocumentAnalysis> DocumentAnalyses { get; set; } = default!;
    public DbSet<ExtractedField> ExtractedFields { get; set; } = default!;
    public DbSet<ClaimFinding> ClaimFindings { get; set; } = default!;
    public DbSet<ClaimAnalysis> ClaimAnalyses { get; set; } = default!;
    public DbSet<ClaimRequirementSet> ClaimRequirementSets { get; set; } = default!;
    public DbSet<FieldDecision> FieldDecisions { get; set; } = default!;
    public DbSet<ClaimNote> ClaimNotes { get; set; } = default!;
    public DbSet<ClaimTask> ClaimTasks { get; set; } = default!;
    public DbSet<OrganizationMembership> OrganizationMemberships { get; set; } = default!;
    public DbSet<OutgoingEventRecord> OutgoingEvents { get; set; } = default!;
    public DbSet<IncomingEventRecord> IncomingEvents { get; set; } = default!;

    public EmbaranceDbContext(DbContextOptions<EmbaranceDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.IgnoreJsonValueTypes();
        base.OnModelCreating(builder);
        builder.ConfigureEmbarance();
    }
}
