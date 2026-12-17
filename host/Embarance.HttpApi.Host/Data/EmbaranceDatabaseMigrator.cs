using System;
using System.Threading.Tasks;
using Embarance.EntityFrameworkCore;
using Embarance.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;

namespace Embarance.Data;

/// <summary>
/// Applies migrations and seeds the host (platform admin, OpenIddict clients) at startup, then gives every
/// organization member the permissions their role has now.
/// </summary>
public class EmbaranceDatabaseMigrator : ITransientDependency
{
    private const string AdminEmailKey = "Seed:AdminEmail";
    private const string AdminPasswordKey = "Seed:AdminPassword";

    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmbaranceDatabaseMigrator> _logger;

    public EmbaranceDatabaseMigrator(
        IServiceScopeFactory serviceScopeFactory,
        IConfiguration configuration,
        ILogger<EmbaranceDatabaseMigrator> logger
    )
    {
        _serviceScopeFactory = serviceScopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task MigrateSchemaAsync()
    {
        using var scope = _serviceScopeFactory.CreateScope();
        _logger.LogInformation("Applying database migrations...");
        await scope.ServiceProvider.GetRequiredService<EmbaranceHttpApiHostDbContext>().Database.MigrateAsync();
    }

    public async Task SeedAsync()
    {
        using var scope = _serviceScopeFactory.CreateScope();
        _logger.LogInformation("Seeding host data...");
        await scope.ServiceProvider.GetRequiredService<IDataSeeder>().SeedAsync(
            new DataSeedContext()
                .WithProperty(IdentityDataSeedContributor.AdminEmailPropertyName,
                    _configuration[AdminEmailKey] ?? IdentityDataSeedContributor.AdminEmailDefaultValue)
                .WithProperty(IdentityDataSeedContributor.AdminPasswordPropertyName, GetAdminPassword()));
        var memberships = await scope.ServiceProvider.GetRequiredService<MembershipPermissionSynchronizer>().SyncAsync();
        _logger.LogInformation("Permissions of {MembershipCount} organization members are up to date. Database is ready.", memberships);
    }

    /// <summary>The platform admin's first password comes from the environment; there is deliberately no default.</summary>
    private string GetAdminPassword()
    {
        var password = _configuration[AdminPasswordKey];
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Seed:AdminPassword must be set (environment variable Seed__AdminPassword) before seeding.");
        }

        return password;
    }
}
