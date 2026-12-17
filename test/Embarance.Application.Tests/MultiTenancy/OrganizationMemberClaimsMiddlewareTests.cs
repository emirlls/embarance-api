using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Embarance.Security;
using Microsoft.AspNetCore.Http;
using Shouldly;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using System.Security.Principal;
using Xunit;

namespace Embarance.MultiTenancy;

public class OrganizationMemberClaimsMiddlewareTests : EmbaranceApplicationTestBase
{
    private async Task<ClaimsPrincipal> RunAsync(ClaimsPrincipal user, Guid? organization)
    {
        var httpContext = new DefaultHttpContext { User = user };
        ClaimsPrincipal? seen = null;
        using (GetRequiredService<ICurrentTenant>().Change(organization))
        {
            await new OrganizationMemberClaimsMiddleware(GetRequiredService<ICurrentTenant>())
                .InvokeAsync(httpContext, context =>
                {
                    seen = context.User;
                    return Task.CompletedTask;
                });
        }

        return seen.ShouldNotBeNull();
    }

    [Fact]
    public async Task An_account_working_in_its_organization_acts_as_one_of_its_users()
    {
        var user = await RunAsync(TestUsers.Manager.ToAccountPrincipal(), TestUsers.TenantA);

        user.FindTenantId().ShouldBe(TestUsers.TenantA);
        user.FindUserId().ShouldBe(TestUsers.Manager.Id);
    }

    [Fact]
    public async Task On_the_platform_side_and_for_visitors_nothing_is_added()
    {
        (await RunAsync(TestUsers.Manager.ToAccountPrincipal(), null)).FindTenantId().ShouldBeNull();
        (await RunAsync(new ClaimsPrincipal(new ClaimsIdentity()), TestUsers.TenantA)).FindTenantId().ShouldBeNull();
    }
}
