using Embarance.Analysis;
using Embarance.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Analysis;

public class ExtractedFieldConfiguration : IEntityTypeConfiguration<ExtractedField>
{
    public void Configure(EntityTypeBuilder<ExtractedField> builder)
    {
        builder.ToTable("extracted_fields", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Key).IsRequired().HasMaxLength(ProcessingConstants.FieldKeyMaxLength);
        builder.Property(x => x.Value).IsRequired().HasMaxLength(ProcessingConstants.FieldValueMaxLength);
        builder.Property(x => x.NormalizedValue).HasMaxLength(ProcessingConstants.FieldValueMaxLength);
        builder.Property(x => x.SourceText).IsRequired().HasMaxLength(ProcessingConstants.SourceTextMaxLength);
        builder.Ignore(x => x.NeedsReview);
        // Known only for OCR'd pages; one small JSON document (jsonb in PostgreSQL), like the OCR lines of a page.
        builder.OwnsOne(x => x.BoundingBox, box => box.ToJson());

        // Cross-document comparison (Faz 5) looks values up by key and normal form.
        builder.HasIndex(x => new { x.TenantId, x.Key, x.NormalizedValue });
    }
}
