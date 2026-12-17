using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Analysis;

public class DocumentAnalysisConfiguration : IEntityTypeConfiguration<DocumentAnalysis>
{
    public void Configure(EntityTypeBuilder<DocumentAnalysis> builder)
    {
        builder.ToTable("document_analyses", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ModelName).IsRequired().HasMaxLength(ProcessingConstants.ModelNameMaxLength);
        builder.Property(x => x.PromptVersion).IsRequired().HasMaxLength(ProcessingConstants.PromptVersionMaxLength);

        builder.HasMany(x => x.Fields).WithOne().HasForeignKey(x => x.DocumentAnalysisId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Fields).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne<ClaimDocument>().WithMany().HasForeignKey(x => x.ClaimDocumentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DocumentVersion>().WithMany().HasForeignKey(x => x.DocumentVersionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.DocumentVersionId, x.CreationTime });
        builder.HasIndex(x => new { x.TenantId, x.ClaimDocumentId });
    }
}
