using System.Linq;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Dtos.Platform;
using Embarance.Enums;
using Embarance.Security;
using Embarance.Services.Platform;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Xunit;

namespace Embarance.Platform;

public class PlatformUserTests : PlatformTestBase
{
    private IPlatformUserAppService Users => GetRequiredService<IPlatformUserAppService>();

    [Fact]
    public async Task Every_account_is_listed_with_its_organizations_and_roles()
    {
        using (AsPlatformAdmin())
        {
            var all = await Users.GetListAsync(new PlatformUserListInput { MaxResultCount = 100 });
            all.TotalCount.ShouldBe(TestUsers.All.Count + 1);
            all.Items.Single(u => u.Id == TestUsers.PlatformAdmin.Id).IsPlatformAdmin.ShouldBeTrue();

            var elif = (await Users.GetListAsync(new PlatformUserListInput { Filter = "ELIF@" })).Items.ShouldHaveSingleItem();
            var membership = elif.Organizations.ShouldHaveSingleItem();
            (membership.OrganizationId, membership.OrganizationName, membership.Role, membership.IsActive)
                .ShouldBe((TestUsers.TenantB, "ornek-kasko", EmbaranceRole.ClaimsManager, true));
            elif.IsPlatformAdmin.ShouldBeFalse();
        }
    }

    [Fact]
    public async Task Accounts_can_be_narrowed_to_one_organization_and_paged()
    {
        using (AsPlatformAdmin())
        {
            var b = await Users.GetListAsync(new PlatformUserListInput { OrganizationId = TestUsers.TenantB });
            b.Items.Select(u => u.UserName).ShouldBe(["can", "deniz", "elif"], ignoreOrder: true);

            var page = await Users.GetListAsync(new PlatformUserListInput { MaxResultCount = 2, SkipCount = 2 });
            (page.TotalCount, page.Items.Count).ShouldBe((TestUsers.All.Count + 1, 2));
        }
    }

    [Fact]
    public async Task An_account_is_disabled_and_enabled_again()
    {
        using (AsPlatformAdmin())
        {
            await Users.DisableAsync(TestUsers.Adjuster.Id);
            (await Users.GetListAsync(new PlatformUserListInput { Filter = "mehmet" })).Items.Single().IsActive.ShouldBeFalse();

            await Users.EnableAsync(TestUsers.Adjuster.Id);
            (await Users.GetListAsync(new PlatformUserListInput { Filter = "mehmet" })).Items.Single().IsActive.ShouldBeTrue();
        }
    }

    [Fact]
    public async Task The_platform_admin_cannot_disable_their_own_account()
    {
        using (AsPlatformAdmin())
        {
            var error = await Should.ThrowAsync<BusinessException>(() => Users.DisableAsync(TestUsers.PlatformAdmin.Id));
            error.Code.ShouldBe(ExceptionCodes.Platform.CannotDisableSelf);
        }
    }

    [Fact]
    public async Task Members_cannot_list_the_platforms_accounts()
    {
        using (LoginAs(TestUsers.Admin))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => Users.GetListAsync(new PlatformUserListInput()));
        }
    }
}
