using Embarance.Constants;
using Embarance.Documents;
using Embarance.Processing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Processing;

public class DocumentProcessingJobConfiguration : IEntityTypeConfiguration<DocumentProcessingJob>
{
    public void Configure(EntityTypeBuilder<DocumentProcessingJob> builder)
    {
        builder.ToTable("document_processing_jobs", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.LastErrorCode).HasMaxLength(ProcessingConstants.ErrorCodeMaxLength);
        builder.Property(x => x.EngineName).HasMaxLength(ProcessingConstants.EngineNameMaxLength);
        builder.Property(x => x.EngineVersion).HasMaxLength(ProcessingConstants.EngineVersionMaxLength);

        builder.HasOne<ClaimDocument>().WithMany().HasForeignKey(x => x.ClaimDocumentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DocumentVersion>().WithMany().HasForeignKey(x => x.DocumentVersionId).OnDelete(DeleteBehavior.Restrict);

        // The worker's query: due jobs across tenants.
        builder.HasIndex(x => new { x.Status, x.NextAttemptAt });
        builder.HasIndex(x => new { x.TenantId, x.ClaimDocumentId });
        builder.HasIndex(x => x.DocumentVersionId);
    }
}
