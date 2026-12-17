using Embarance.Constants;
using Embarance.Extensions;
using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.DistributedEvents;

namespace Embarance.EntityFrameworkCore;

public static class EmbaranceDbContextModelCreatingExtensions
{
    /// <summary>Embarance tables, the event outbox and inbox, all snake_case in the <c>embarance</c> schema.</summary>
    public static void ConfigureEmbarance(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.ApplyConfigurationsFromAssembly(typeof(EmbaranceDbContextModelCreatingExtensions).Assembly);

        builder.ConfigureEventOutbox();
        builder.ConfigureEventInbox();
        builder.Entity<OutgoingEventRecord>().ToTable("outgoing_events", DatabaseConstants.Schema);
        builder.Entity<IncomingEventRecord>().ToTable("incoming_events", DatabaseConstants.Schema);

        builder.ApplySnakeCaseNaming(DatabaseConstants.Schema);
    }
}
