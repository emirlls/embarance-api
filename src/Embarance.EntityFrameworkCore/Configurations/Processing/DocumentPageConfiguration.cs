using Embarance.Constants;
using Embarance.Documents;
using Embarance.Processing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Processing;

public class DocumentPageConfiguration : IEntityTypeConfiguration<DocumentPage>
{
    public void Configure(EntityTypeBuilder<DocumentPage> builder)
    {
        builder.ToTable("document_pages", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Text).IsRequired();
        // OCR lines are read and written with their page only, so they are one JSON document (jsonb in PostgreSQL).
        builder.OwnsMany(x => x.Blocks, blocks => blocks.ToJson());

        builder.HasOne<DocumentVersion>().WithMany().HasForeignKey(x => x.DocumentVersionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.DocumentVersionId, x.PageNumber }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.ClaimDocumentId });
    }
}
