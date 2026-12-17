using System.Linq;
using System.Threading.Tasks;
using Embarance.Security;
using Embarance.Services.Users;
using Shouldly;
using Xunit;

namespace Embarance.Users;

public class UserLookupTests : EmbaranceApplicationTestBase
{
    private IUserLookupAppService LookupAppService => GetRequiredService<IUserLookupAppService>();

    [Fact]
    public async Task Active_members_of_the_own_organization_are_listed_for_assignment()
    {
        using (LoginAs(TestUsers.Adjuster))
        {
            var users = (await LookupAppService.GetListAsync()).Items;

            users.Select(u => u.Id).ShouldBe(
                [TestUsers.Manager.Id, TestUsers.Adjuster.Id, TestUsers.Operator.Id, TestUsers.Auditor.Id, TestUsers.Admin.Id], ignoreOrder: true);
            users.Single(u => u.Id == TestUsers.Manager.Id).UserName.ShouldBe("ayse");
        }
    }
}
