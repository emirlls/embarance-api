using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Embarance.Security;
using Embarance.Services.Platform;
using Shouldly;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Xunit;

namespace Embarance.Platform;

/// <summary>The platform services read and change every organization; members of an organization reach none of them.</summary>
public class PlatformAccessTests : PlatformTestBase
{
    private Dictionary<string, Func<Task>> Calls() => new()
    {
        [$"{nameof(IPlatformOverviewAppService)}.{nameof(IPlatformOverviewAppService.GetAsync)}"] = () =>
            GetRequiredService<IPlatformOverviewAppService>().GetAsync(new PlatformPeriodInput()),
        [$"{nameof(IPlatformOrganizationAppService)}.{nameof(IPlatformOrganizationAppService.GetListAsync)}"] = () =>
            GetRequiredService<IPlatformOrganizationAppService>().GetListAsync(new PlatformOrganizationListInput()),
        [$"{nameof(IPlatformOrganizationAppService)}.{nameof(IPlatformOrganizationAppService.GetAsync)}"] = () =>
            GetRequiredService<IPlatformOrganizationAppService>().GetAsync(TestUsers.TenantA),
        [$"{nameof(IPlatformUserAppService)}.{nameof(IPlatformUserAppService.GetListAsync)}"] = () =>
            GetRequiredService<IPlatformUserAppService>().GetListAsync(new PlatformUserListInput()),
        [$"{nameof(IPlatformUserAppService)}.{nameof(IPlatformUserAppService.DisableAsync)}"] = () =>
            GetRequiredService<IPlatformUserAppService>().DisableAsync(TestUsers.Adjuster.Id),
        [$"{nameof(IPlatformUserAppService)}.{nameof(IPlatformUserAppService.EnableAsync)}"] = () =>
            GetRequiredService<IPlatformUserAppService>().EnableAsync(TestUsers.Adjuster.Id),
        [$"{nameof(IPlatformAnalyticsAppService)}.{nameof(IPlatformAnalyticsAppService.GetAsync)}"] = () =>
            GetRequiredService<IPlatformAnalyticsAppService>().GetAsync(new PlatformPeriodInput())
    };

    [Fact]
    public void Every_platform_service_method_is_checked()
    {
        var methods = typeof(IPlatformUserAppService).Assembly.GetTypes()
            .Where(t => t.IsInterface && t.Name.StartsWith("IPlatform") && t.Namespace == typeof(IPlatformUserAppService).Namespace
                && typeof(IApplicationService).IsAssignableFrom(t) && t != typeof(IPlatformSettingsAppService))
            .SelectMany(t => t.GetMethods().Select(m => $"{t.Name}.{m.Name}"))
            .ToHashSet();

        methods.ShouldBe(Calls().Keys.ToHashSet(), ignoreOrder: true);
    }

    [Fact]
    public async Task An_organization_admin_reaches_none_of_them()
    {
        foreach (var (name, call) in Calls())
        {
            using (LoginAs(TestUsers.Admin))
            {
                await Should.ThrowAsync<AbpAuthorizationException>(call, name);
            }
        }
    }
}
