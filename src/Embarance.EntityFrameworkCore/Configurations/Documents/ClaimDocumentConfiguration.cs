using Embarance.Claims;
using Embarance.Constants;
using Embarance.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Documents;

public class ClaimDocumentConfiguration : IEntityTypeConfiguration<ClaimDocument>
{
    public void Configure(EntityTypeBuilder<ClaimDocument> builder)
    {
        builder.ToTable("claim_documents", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.RejectionReason).HasMaxLength(DocumentConstants.RejectionReasonMaxLength);
        builder.Ignore(x => x.CurrentVersion);
        builder.Ignore(x => x.IsEditable);

        builder.HasOne<ClaimFile>().WithMany().HasForeignKey(x => x.ClaimFileId).IsRequired().OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Versions).WithOne().HasForeignKey(x => x.ClaimDocumentId).IsRequired();
        builder.Navigation(x => x.Versions).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.TenantId, x.ClaimFileId });
    }
}
