using Embarance.Claims;
using Embarance.Constants;
using Embarance.Reviews;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Reviews;

public class ClaimNoteConfiguration : IEntityTypeConfiguration<ClaimNote>
{
    public void Configure(EntityTypeBuilder<ClaimNote> builder)
    {
        builder.ToTable("claim_notes", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Text).IsRequired().HasMaxLength(ReviewConstants.NoteTextMaxLength);

        builder.HasOne<ClaimFile>().WithMany().HasForeignKey(x => x.ClaimFileId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ClaimFileId, x.CreationTime });
    }
}
