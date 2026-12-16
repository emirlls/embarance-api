using Embarance.Claims;
using Embarance.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Claims;

public class ClaimStatusHistoryConfiguration : IEntityTypeConfiguration<ClaimStatusHistory>
{
    public void Configure(EntityTypeBuilder<ClaimStatusHistory> builder)
    {
        builder.ToTable("claim_status_history", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Note).HasMaxLength(ClaimConstants.StatusNoteMaxLength);
        builder.HasIndex(x => new { x.ClaimFileId, x.ChangedAt });
    }
}
