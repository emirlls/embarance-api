using Embarance.Claims;
using Embarance.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Claims;

public class ClaimFileConfiguration : IEntityTypeConfiguration<ClaimFile>
{
    public void Configure(EntityTypeBuilder<ClaimFile> builder)
    {
        builder.ToTable("claim_files", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.ClaimNumber).IsRequired().HasMaxLength(ClaimConstants.NumberMaxLength);
        builder.Property(x => x.ExternalReference).HasMaxLength(ClaimConstants.ExternalReferenceMaxLength);
        builder.Property(x => x.PolicyNumber).HasMaxLength(ClaimConstants.PolicyNumberMaxLength);
        builder.Property(x => x.InsuredName).HasMaxLength(ClaimConstants.InsuredNameMaxLength);
        builder.Property(x => x.PlateNumber).HasMaxLength(ClaimConstants.PlateNumberMaxLength);
        builder.Property(x => x.IncidentLocation).HasMaxLength(ClaimConstants.IncidentLocationMaxLength);
        builder.Property(x => x.Description).HasMaxLength(ClaimConstants.DescriptionMaxLength);

        builder.HasMany(x => x.StatusHistory).WithOne().HasForeignKey(x => x.ClaimFileId).IsRequired();
        builder.Navigation(x => x.StatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.TenantId, x.ClaimNumber }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.AssignedUserId });
        builder.HasIndex(x => new { x.TenantId, x.PlateNumber });
        builder.HasIndex(x => new { x.TenantId, x.PolicyNumber });
    }
}
