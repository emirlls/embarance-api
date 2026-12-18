using System;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Dtos.Platform;
using Embarance.Enums;
using Embarance.Fakes;
using Embarance.Security;
using Embarance.Services.Platform;
using Shouldly;
using Volo.Abp.Domain.Entities;
using Xunit;

namespace Embarance.Platform;

public class PlatformOrganizationTests : PlatformTestBase
{
    private IPlatformOrganizationAppService Organizations => GetRequiredService<IPlatformOrganizationAppService>();

    [Fact]
    public async Task Each_organization_shows_its_administrator_members_claims_documents_and_last_activity()
    {
        await SeedActivityAsync();

        using (AsPlatformAdmin())
        {
            var list = await Organizations.GetListAsync(new PlatformOrganizationListInput());

            list.TotalCount.ShouldBe(3);
            var a = list.Items.Single(o => o.Id == TestUsers.TenantA);
            (a.Name, a.AdminName, a.AdminEmail, a.Members, a.Claims, a.Documents).ShouldBe(("leylek-sigorta", "emir", "emir@example.test", 5, 1, 1));
            a.LastActivityAt.ShouldNotBeNull();
            var b = list.Items.Single(o => o.Id == TestUsers.TenantB);
            (b.AdminName, b.Members, b.Claims, b.Documents).ShouldBe(("can", 3, 2, 2));
            var empty = list.Items.Single(o => o.Id == FakeOrganizationDirectory.EmptyOrganization);
            (empty.AdminName, empty.Members, empty.Claims, empty.Documents, empty.LastActivityAt).ShouldBe((null, 0, 0, 0, null));
        }
    }

    [Fact]
    public async Task Organizations_are_found_by_name()
    {
        using (AsPlatformAdmin())
        {
            var list = await Organizations.GetListAsync(new PlatformOrganizationListInput { Filter = "KASKO" });

            list.Items.ShouldHaveSingleItem().Id.ShouldBe(TestUsers.TenantB);
        }
    }

    [Fact]
    public async Task An_organization_lists_its_members_with_their_roles()
    {
        using (AsPlatformAdmin())
        {
            var detail = await Organizations.GetAsync(TestUsers.TenantA);

            detail.MemberList.Count.ShouldBe(5);
            detail.MemberList.ShouldContain(m => m.UserName == "zeynep" && m.Email == "zeynep@example.test" && m.Role == EmbaranceRole.DocumentOperator && m.IsActive);
            await Should.ThrowAsync<EntityNotFoundException>(() => Organizations.GetAsync(Guid.NewGuid()));
        }
    }
}
