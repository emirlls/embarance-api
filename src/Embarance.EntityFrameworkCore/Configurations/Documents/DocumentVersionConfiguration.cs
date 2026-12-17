using Embarance.Constants;
using Embarance.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Documents;

public class DocumentVersionConfiguration : IEntityTypeConfiguration<DocumentVersion>
{
    public void Configure(EntityTypeBuilder<DocumentVersion> builder)
    {
        builder.ToTable("document_versions", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.FileName).IsRequired().HasMaxLength(DocumentConstants.FileNameMaxLength);
        builder.Property(x => x.ContentType).IsRequired().HasMaxLength(DocumentConstants.ContentTypeMaxLength);
        builder.Property(x => x.Sha256).IsRequired().HasMaxLength(DocumentConstants.Sha256Length).IsFixedLength();
        builder.Property(x => x.StorageKey).IsRequired().HasMaxLength(DocumentConstants.StorageKeyMaxLength);

        builder.HasIndex(x => new { x.ClaimDocumentId, x.VersionNumber }).IsUnique();
        builder.HasIndex(x => new { x.ClaimDocumentId, x.Sha256 }).IsUnique();
    }
}
