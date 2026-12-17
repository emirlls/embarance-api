using Embarance.Constants;
using Embarance.Extensions;
using Embarance.Findings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Findings;

public class ClaimRequirementSetConfiguration : IEntityTypeConfiguration<ClaimRequirementSet>
{
    public void Configure(EntityTypeBuilder<ClaimRequirementSet> builder)
    {
        builder.ToTable("claim_requirement_sets", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Documents).HasJsonConversion();
        builder.HasIndex(x => x.TenantId).IsUnique();
    }
}
