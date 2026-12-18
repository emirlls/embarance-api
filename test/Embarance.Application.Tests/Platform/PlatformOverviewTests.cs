using System.Linq;
using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Embarance.Fakes;
using Embarance.Security;
using Embarance.Services.Platform;
using Shouldly;
using Volo.Abp.Authorization;
using Volo.Abp.Validation;
using Xunit;

namespace Embarance.Platform;

public class PlatformOverviewTests : PlatformTestBase
{
    private IPlatformOverviewAppService Overview => GetRequiredService<IPlatformOverviewAppService>();

    [Fact]
    public async Task Counts_every_organization_account_claim_and_document_of_the_platform()
    {
        await SeedActivityAsync();

        PlatformOverviewDto overview;
        using (AsPlatformAdmin())
        {
            overview = await Overview.GetAsync(new PlatformPeriodInput { Days = 7 });
        }

        overview.Organizations.ShouldBe(3);
        overview.Accounts.ShouldBe(TestUsers.All.Count + 1);
        overview.Claims.ShouldBe(3);
        overview.Documents.ShouldBe(3);
        overview.DocumentsUploaded.ShouldBe(3);
        overview.UploadsByDay.Count.ShouldBe(7);
        overview.UploadsByDay.Last().Count.ShouldBe(3);
        overview.UploadsByDay.Take(6).ShouldAllBe(d => d.Count == 0);
    }

    [Fact]
    public async Task Lists_organizations_by_claims_and_the_newest_organizations_first()
    {
        await SeedActivityAsync();

        PlatformOverviewDto overview;
        using (AsPlatformAdmin())
        {
            overview = await Overview.GetAsync(new PlatformPeriodInput());
        }

        overview.ClaimsByOrganization.Select(o => (o.Name, o.Count)).ShouldBe([("ornek-kasko", 2), ("leylek-sigorta", 1)]);
        overview.RecentOrganizations.Select(o => o.Name).ShouldBe(["bos-kurum", "ornek-kasko", "leylek-sigorta"]);
        overview.RecentAccounts.Count.ShouldBe(5);
    }

    [Fact]
    public async Task Only_the_platform_admin_sees_the_platform()
    {
        using (LoginAs(TestUsers.Admin))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => Overview.GetAsync(new PlatformPeriodInput()));
        }
    }

    [Fact]
    public async Task The_period_is_seven_thirty_or_ninety_days()
    {
        using (AsPlatformAdmin())
        {
            await Should.ThrowAsync<AbpValidationException>(() => Overview.GetAsync(new PlatformPeriodInput { Days = 5 }));
        }
    }
}
