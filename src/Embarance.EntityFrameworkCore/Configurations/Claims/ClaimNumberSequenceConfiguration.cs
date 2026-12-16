using Embarance.Claims;
using Embarance.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Claims;

public class ClaimNumberSequenceConfiguration : IEntityTypeConfiguration<ClaimNumberSequence>
{
    public void Configure(EntityTypeBuilder<ClaimNumberSequence> builder)
    {
        builder.ToTable("claim_number_sequences", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.HasIndex(x => new { x.TenantId, x.Year }).IsUnique();
    }
}
