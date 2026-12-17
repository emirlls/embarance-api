using Embarance.Claims;
using Embarance.Constants;
using Embarance.Reviews;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Reviews;

public class ClaimTaskConfiguration : IEntityTypeConfiguration<ClaimTask>
{
    public void Configure(EntityTypeBuilder<ClaimTask> builder)
    {
        builder.ToTable("claim_tasks", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Title).IsRequired().HasMaxLength(ReviewConstants.TaskTitleMaxLength);
        builder.Property(x => x.Description).HasMaxLength(ReviewConstants.TaskDescriptionMaxLength);

        builder.HasOne<ClaimFile>().WithMany().HasForeignKey(x => x.ClaimFileId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ClaimFileId, x.CreationTime });
        builder.HasIndex(x => new { x.TenantId, x.AssignedUserId, x.Status, x.DueAt });
    }
}
