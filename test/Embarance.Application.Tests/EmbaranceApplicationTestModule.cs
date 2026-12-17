using Embarance.Analysis;
using System;
using System.Linq;
using System.Threading;
using Embarance.EntityFrameworkCore;
using Embarance.Fakes;
using Embarance.Findings;
using Embarance.Processing;
using Embarance.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.BlobStoring;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.TenantManagement;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Embarance;

/// <summary>
/// The real application and EF Core layers on an in-memory SQLite database; object storage is in memory and the
/// event bus is local. Users and tenants live in the host database, so their repositories are substitutes.
/// </summary>
[DependsOn(
    typeof(EmbaranceApplicationModule),
    typeof(EmbaranceEntityFrameworkCoreModule),
    typeof(EmbaranceTestBaseModule),
    typeof(AbpEntityFrameworkCoreSqliteModule)
)]
public class EmbaranceApplicationTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpClockOptions>(options => options.Kind = DateTimeKind.Utc);
        Configure<AbpAuditingOptions>(options => options.IsEnabled = false);
        Configure<AbpBlobStoringOptions>(options =>
            options.Containers.ConfigureDefault(container => container.ProviderType = typeof(InMemoryBlobProvider)));
        Configure<PermissionManagementOptions>(options =>
        {
            options.SaveStaticPermissionsToDatabase = false;
            options.IsDynamicPermissionStoreEnabled = false;
        });

        Configure<AbpBackgroundWorkerOptions>(options => options.IsEnabled = false);
        context.Services.AddAlwaysDisableUnitOfWorkTransaction();
        context.Services.AddSingleton<TestClock>();
        context.Services.Replace(ServiceDescriptor.Singleton<IDocumentTextExtractor>(provider =>
            provider.GetRequiredService<FakeDocumentTextExtractor>()));
        context.Services.Replace(ServiceDescriptor.Singleton<IDocumentAnalyzer>(provider =>
            provider.GetRequiredService<FakeDocumentAnalyzer>()));
        context.Services.Replace(ServiceDescriptor.Singleton<IClaimSummarizer>(provider =>
            provider.GetRequiredService<FakeClaimSummarizer>()));
        context.Services.Replace(ServiceDescriptor.Transient<ClaimAnalysisInputLoader, FaultyClaimAnalysisInputLoader>());
        context.Services.Replace(ServiceDescriptor.Singleton<IClock>(provider => provider.GetRequiredService<TestClock>()));
        context.Services.Replace(ServiceDescriptor.Singleton<IDynamicPermissionDefinitionStore, NullDynamicPermissionDefinitionStore>());
        context.Services.Replace(ServiceDescriptor.Transient<IPermissionChecker, RolePermissionChecker>());
        context.Services.TryAddSingleton(_ => Substitute.For<ITenantRepository>());
        // The identity manager checks passwords here; its other stores are never reached in these tests.
        context.Services.TryAddSingleton(_ => Substitute.For<IIdentityRoleRepository>());
        context.Services.TryAddSingleton(_ => Substitute.For<IOrganizationUnitRepository>());
        context.Services.TryAddSingleton(_ => Substitute.For<IIdentityLinkUserRepository>());
        context.Services.AddSingleton<RecordingOrganizationProvisioner>();
        context.Services.Replace(ServiceDescriptor.Transient<Embarance.Tenancy.IOrganizationProvisioner>(provider =>
            provider.GetRequiredService<RecordingOrganizationProvisioner>()));
        context.Services.AddSingleton<InMemorySettingStore>();
        context.Services.Replace(ServiceDescriptor.Singleton<Volo.Abp.Settings.ISettingStore>(provider =>
            provider.GetRequiredService<InMemorySettingStore>()));
        context.Services.Replace(ServiceDescriptor.Singleton<Embarance.Tenancy.IGlobalSettingWriter>(provider =>
            provider.GetRequiredService<InMemorySettingStore>()));
        // The test database has no audit tables; tests set what the audit store answers.
        context.Services.Replace(ServiceDescriptor.Singleton(_ => Substitute.For<Volo.Abp.AuditLogging.IAuditLogRepository>()));
        context.Services.Replace(ServiceDescriptor.Singleton(_ => CreateUserRepository()));

        var connection = CreateDatabaseAndGetConnection();
        Configure<AbpDbContextOptions>(options =>
            options.Configure(configurationContext => configurationContext.DbContextOptions.UseSqlite(connection)));
    }

    /// <summary>Knows exactly the test users, each in its own tenant.</summary>
    private static IIdentityUserRepository CreateUserRepository()
    {
        var repository = Substitute.For<IIdentityUserRepository>();
        repository.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var user = TestUsers.All.FirstOrDefault(u => u.Id == call.ArgAt<Guid>(0));
                return user is null ? null : new IdentityUser(user.Id, user.UserName, $"{user.UserName}@example.test", user.TenantId);
            });
        // Like the real repository the list holds active and inactive users; it ignores the tenant filter here, so
        // services must not rely on it alone.
        repository.GetListAsync().ReturnsForAnyArgs(_ => TestUsers.All
            .Select(u => new IdentityUser(u.Id, u.UserName, $"{u.UserName}@example.test", u.TenantId))
            .ToList());
        return repository;
    }

    private static SqliteConnection CreateDatabaseAndGetConnection()
    {
        var connection = new AbpUnitTestSqliteConnection("Data Source=:memory:");
        connection.Open();

        new EmbaranceDbContext(new DbContextOptionsBuilder<EmbaranceDbContext>().UseSqlite(connection).Options)
            .GetService<IRelationalDatabaseCreator>()
            .CreateTables();

        return connection;
    }
}
