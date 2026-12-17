using Embarance.Claims;
using Embarance.Constants;
using Embarance.Extensions;
using Embarance.Findings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Findings;

public class ClaimFindingConfiguration : IEntityTypeConfiguration<ClaimFinding>
{
    public void Configure(EntityTypeBuilder<ClaimFinding> builder)
    {
        builder.ToTable("claim_findings", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.RuleCode).IsRequired().HasMaxLength(FindingConstants.RuleCodeMaxLength);
        builder.Property(x => x.FieldKey).HasMaxLength(ProcessingConstants.FieldKeyMaxLength);
        builder.Property(x => x.Subject).IsRequired().HasMaxLength(FindingConstants.SubjectMaxLength);
        builder.Property(x => x.Fingerprint).IsRequired().HasMaxLength(FindingConstants.FingerprintMaxLength);
        builder.Property(x => x.ReviewNote).HasMaxLength(FindingConstants.ReviewNoteMaxLength);
        builder.Property(x => x.Evidence).HasJsonConversion();
        builder.Property(x => x.ReviewHistory).HasJsonConversion();

        builder.HasOne<ClaimFile>().WithMany().HasForeignKey(x => x.ClaimFileId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ClaimFileId, x.Fingerprint }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.IsActive, x.ReviewStatus });
    }
}
