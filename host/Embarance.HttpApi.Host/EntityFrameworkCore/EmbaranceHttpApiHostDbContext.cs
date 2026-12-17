using Embarance.Claims;
using Embarance.Documents;
using Embarance.Findings;
using Embarance.Analysis;
using Embarance.Processing;
using Embarance.Identity;
using Embarance.Reviews;
using Embarance.Extensions;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.AuditLogging;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.DistributedEvents;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.OpenIddict.Applications;
using Volo.Abp.OpenIddict.Authorizations;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.OpenIddict.Scopes;
using Volo.Abp.OpenIddict.Tokens;
using Volo.Abp.PermissionManagement;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;
using Embarance.Constants;

namespace Embarance.EntityFrameworkCore;

/// <summary>
/// The single runtime DbContext: it replaces every module context, so business rows, audit logs and the event
/// outbox are written in one transaction. Migrations are generated from it.
/// </summary>
[ReplaceDbContext(typeof(IEmbaranceDbContext))]
[ReplaceDbContext(typeof(IIdentityDbContext))]
[ReplaceDbContext(typeof(IOpenIddictDbContext))]
[ReplaceDbContext(typeof(IPermissionManagementDbContext))]
[ReplaceDbContext(typeof(ISettingManagementDbContext))]
[ReplaceDbContext(typeof(ITenantManagementDbContext))]
[ReplaceDbContext(typeof(IAuditLoggingDbContext))]
[ConnectionStringName(DatabaseConstants.ConnectionStringName)]
public class EmbaranceHttpApiHostDbContext :
    AbpDbContext<EmbaranceHttpApiHostDbContext>,
    IEmbaranceDbContext,
    IIdentityDbContext,
    IOpenIddictDbContext,
    IPermissionManagementDbContext,
    ISettingManagementDbContext,
    ITenantManagementDbContext,
    IAuditLoggingDbContext,
    IHasEventOutbox,
    IHasEventInbox
{
    // Embarance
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

    // Identity
    public DbSet<IdentityUser> Users { get; set; } = default!;
    public DbSet<IdentityRole> Roles { get; set; } = default!;
    public DbSet<IdentityClaimType> ClaimTypes { get; set; } = default!;
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; } = default!;
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; } = default!;
    public DbSet<IdentityLinkUser> LinkUsers { get; set; } = default!;
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; } = default!;
    public DbSet<IdentitySession> Sessions { get; set; } = default!;

    // OpenIddict
    public DbSet<OpenIddictApplication> Applications { get; set; } = default!;
    public DbSet<OpenIddictAuthorization> Authorizations { get; set; } = default!;
    public DbSet<OpenIddictScope> Scopes { get; set; } = default!;
    public DbSet<OpenIddictToken> Tokens { get; set; } = default!;

    // Permission management
    public DbSet<PermissionGroupDefinitionRecord> PermissionGroups { get; set; } = default!;
    public DbSet<PermissionDefinitionRecord> Permissions { get; set; } = default!;
    public DbSet<PermissionGrant> PermissionGrants { get; set; } = default!;
    public DbSet<ResourcePermissionGrant> ResourcePermissionGrants { get; set; } = default!;

    // Setting management
    public DbSet<Setting> Settings { get; set; } = default!;
    public DbSet<SettingDefinitionRecord> SettingDefinitionRecords { get; set; } = default!;

    // Tenant management
    public DbSet<Tenant> Tenants { get; set; } = default!;
    public DbSet<TenantConnectionString> TenantConnectionStrings { get; set; } = default!;

    // Audit logging
    public DbSet<AuditLog> AuditLogs { get; set; } = default!;
    public DbSet<AuditLogExcelFile> AuditLogExcelFiles { get; set; } = default!;

    static EmbaranceHttpApiHostDbContext()
    {
        ModuleTablePrefixes.Apply();
    }

    public EmbaranceHttpApiHostDbContext(DbContextOptions<EmbaranceHttpApiHostDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.IgnoreJsonValueTypes();
        base.OnModelCreating(builder);

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureTenantManagement();
        builder.ConfigureAuditLogging();
        builder.ConfigureEmbarance();

        builder.ApplySnakeCaseNamingToAllTables();
    }
}
