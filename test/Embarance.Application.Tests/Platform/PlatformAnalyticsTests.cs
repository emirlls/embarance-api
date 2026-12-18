using System.Linq;
using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Embarance.Fakes;
using Embarance.Security;
using Embarance.Services.Platform;
using Shouldly;
using Xunit;

namespace Embarance.Platform;

public class PlatformAnalyticsTests : PlatformTestBase
{
    [Fact]
    public async Task Measures_the_whole_platform_and_each_organization_on_its_own()
    {
        await SeedActivityAsync();

        PlatformAnalyticsDto analytics;
        using (AsPlatformAdmin())
        {
            analytics = await GetRequiredService<IPlatformAnalyticsAppService>().GetAsync(new PlatformPeriodInput());
        }

        analytics.Overall.DocumentVersionsUploaded.ShouldBe(3);
        analytics.ByOrganization.Count.ShouldBe(3);
        analytics.ByOrganization.Single(o => o.OrganizationId == TestUsers.TenantA).DocumentsUploaded.ShouldBe(1);
        analytics.ByOrganization.Single(o => o.OrganizationId == TestUsers.TenantB).DocumentsUploaded.ShouldBe(2);
        var empty = analytics.ByOrganization.Single(o => o.OrganizationId == FakeOrganizationDirectory.EmptyOrganization);
        (empty.Name, empty.DocumentsUploaded, empty.TextExtractionSuccessRate).ShouldBe(("bos-kurum", 0, null));
    }
}
