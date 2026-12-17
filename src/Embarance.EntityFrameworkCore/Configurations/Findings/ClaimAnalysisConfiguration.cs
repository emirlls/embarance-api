using Embarance.Claims;
using Embarance.Constants;
using Embarance.Extensions;
using Embarance.Findings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Embarance.Configurations.Findings;

public class ClaimAnalysisConfiguration : IEntityTypeConfiguration<ClaimAnalysis>
{
    public void Configure(EntityTypeBuilder<ClaimAnalysis> builder)
    {
        builder.ToTable("claim_analyses", DatabaseConstants.Schema);
        builder.ConfigureByConvention();

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.LastErrorCode).HasMaxLength(ProcessingConstants.ErrorCodeMaxLength);
        builder.Property(x => x.SummaryModel).HasMaxLength(ProcessingConstants.ModelNameMaxLength);
        builder.Property(x => x.SummaryPromptVersion).HasMaxLength(ProcessingConstants.PromptVersionMaxLength);
        builder.Property(x => x.SummaryWarning).HasMaxLength(FindingConstants.SummaryWarningMaxLength);
        builder.Property(x => x.Summary).HasJsonConversion();

        builder.HasOne<ClaimFile>().WithMany().HasForeignKey(x => x.ClaimFileId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.ClaimFileId).IsUnique();
        builder.HasIndex(x => new { x.Status, x.DueAt });
    }
}
