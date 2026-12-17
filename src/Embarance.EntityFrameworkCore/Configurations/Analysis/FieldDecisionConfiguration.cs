using Embarance.Analysis;
using Embarance.Claims;
using Embarance.Constants;
using Embarance.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Analysis;

public class FieldDecisionConfiguration : IEntityTypeConfiguration<FieldDecision>
{
    public void Configure(EntityTypeBuilder<FieldDecision> builder)
    {
        builder.ToTable("field_decisions", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.FieldKey).IsRequired().HasMaxLength(ProcessingConstants.FieldKeyMaxLength);
        builder.Property(x => x.Value).HasMaxLength(ProcessingConstants.FieldValueMaxLength);
        builder.Property(x => x.NormalizedValue).HasMaxLength(ProcessingConstants.FieldValueMaxLength);
        builder.Property(x => x.Note).HasMaxLength(ReviewConstants.DecisionNoteMaxLength);

        builder.HasOne<ClaimFile>().WithMany().HasForeignKey(x => x.ClaimFileId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ClaimDocument>().WithMany().HasForeignKey(x => x.ClaimDocumentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DocumentVersion>().WithMany().HasForeignKey(x => x.DocumentVersionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.DocumentVersionId, x.FieldKey, x.DecidedAt });
        builder.HasIndex(x => new { x.ClaimFileId, x.DecidedAt });
    }
}
