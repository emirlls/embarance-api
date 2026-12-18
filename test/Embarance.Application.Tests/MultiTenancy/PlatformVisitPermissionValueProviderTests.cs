using System.Threading.Tasks;
using Embarance.Permissions.Claims;
using Embarance.Permissions.Reports;
using Embarance.Security;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Embarance.MultiTenancy;

public class PlatformVisitPermissionValueProviderTests : EmbaranceApplicationTestBase
{
    private async Task<PermissionGrantResult> CheckAsync(TestUser user, System.Guid? tenantId, string permission)
    {
        var provider = ActivatorUtilities.CreateInstance<PlatformVisitPermissionValueProvider>(ServiceProvider, Substitute.For<IPermissionStore>());
        var definition = await GetRequiredService<IPermissionDefinitionManager>().GetAsync(permission);
        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        {
            return await provider.CheckAsync(new PermissionValueCheckContext(definition, user.ToAccountPrincipal()));
        }
    }

    [Theory]
    [InlineData(ClaimPermissions.Default)]
    [InlineData(ClaimPermissions.ViewAll)]
    [InlineData(ReportPermissions.Default)]
    public async Task A_visiting_platform_admin_reads_the_organization(string permission)
    {
        (await CheckAsync(TestUsers.PlatformAdmin, TestUsers.TenantB, permission)).ShouldBe(PermissionGrantResult.Granted);
    }

    [Theory]
    [InlineData(ClaimPermissions.Create)]
    [InlineData(ClaimPermissions.Update)]
    public async Task A_visiting_platform_admin_changes_nothing(string permission)
    {
        (await CheckAsync(TestUsers.PlatformAdmin, TestUsers.TenantB, permission)).ShouldBe(PermissionGrantResult.Undefined);
    }

    [Fact]
    public async Task Members_and_the_platform_side_are_left_to_the_other_providers()
    {
        (await CheckAsync(TestUsers.OtherTenantManager, TestUsers.TenantA, ClaimPermissions.Default)).ShouldBe(PermissionGrantResult.Undefined);
        (await CheckAsync(TestUsers.PlatformAdmin, null, ClaimPermissions.Default)).ShouldBe(PermissionGrantResult.Undefined);
    }
}
