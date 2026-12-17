using System;
using System.IO;
using Embarance.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Embarance.EntityFrameworkCore;

/// <summary>Used by <c>dotnet ef</c> only. The connection string comes from configuration or <c>ConnectionStrings__Default</c>.</summary>
public class EmbaranceHttpApiHostDbContextFactory : IDesignTimeDbContextFactory<EmbaranceHttpApiHostDbContext>
{
    public EmbaranceHttpApiHostDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString(DatabaseConstants.ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Set ConnectionStrings__Default before creating or applying migrations.");
        }

        var options = new DbContextOptionsBuilder<EmbaranceHttpApiHostDbContext>()
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable(DatabaseConstants.MigrationHistoryTable, DatabaseConstants.MigrationHistorySchema))
            .Options;

        return new EmbaranceHttpApiHostDbContext(options);
    }
}
