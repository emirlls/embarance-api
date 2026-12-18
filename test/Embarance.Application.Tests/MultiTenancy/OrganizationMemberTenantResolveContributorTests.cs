using System;
using System.Threading.Tasks;
using Embarance.Security;
using Microsoft.AspNetCore.Http;
using Shouldly;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Embarance.MultiTenancy;

public class OrganizationMemberTenantResolveContributorTests : EmbaranceApplicationTestBase
{
    private async Task<ITenantResolveContext> ResolveAsync(TestUser? user, string? header)
    {
        var accessor = GetRequiredService<IHttpContextAccessor>();
        // A fresh context per call: the accessor keeps it in an async-local.
        accessor.HttpContext = new DefaultHttpContext();
        if (header is not null)
        {
            accessor.HttpContext.Request.Headers["__tenant"] = header;
        }

        var context = new ResolveContext(ServiceProvider);
        using (user is null ? null : GetRequiredService<Volo.Abp.Security.Claims.ICurrentPrincipalAccessor>().Change(user.ToAccountPrincipal()))
        using (GetRequiredService<ICurrentTenant>().Change(null))
        {
            await new OrganizationMemberTenantResolveContributor().ResolveAsync(context);
        }

        return context;
    }

    [Fact]
    public async Task A_member_works_in_the_organization_they_pick()
    {
        var context = await ResolveAsync(TestUsers.Manager, TestUsers.TenantA.ToString());

        context.TenantIdOrName.ShouldBe(TestUsers.TenantA.ToString());
        context.Handled.ShouldBeTrue();
    }

    [Theory]
    [InlineData("10000000-0000-0000-0000-00000000000b")]
    [InlineData("leylek-sigorta")]
    [InlineData(null)]
    public async Task Another_organization_a_code_or_no_pick_leaves_the_account_on_the_platform_side(string? header)
    {
        var context = await ResolveAsync(TestUsers.Manager, header);

        context.TenantIdOrName.ShouldBeNull();
        context.Handled.ShouldBeTrue("no later resolver may read the header unchecked");
    }

    [Fact]
    public async Task The_platform_admin_opens_any_organization_of_the_platform()
    {
        var context = await ResolveAsync(TestUsers.PlatformAdmin, TestUsers.TenantB.ToString());

        context.TenantIdOrName.ShouldBe(TestUsers.TenantB.ToString());
    }

    [Fact]
    public async Task The_platform_admin_stays_on_the_platform_side_for_an_organization_that_does_not_exist()
    {
        var context = await ResolveAsync(TestUsers.PlatformAdmin, Guid.NewGuid().ToString());

        (context.TenantIdOrName, context.Handled).ShouldBe(((string?)null, true));
    }

    [Fact]
    public async Task Visitors_are_left_to_the_other_resolvers()
    {
        var context = await ResolveAsync(null, TestUsers.TenantA.ToString());

        (context.TenantIdOrName, context.Handled).ShouldBe(((string?)null, false));
    }

    private sealed class ResolveContext(IServiceProvider serviceProvider) : ITenantResolveContext
    {
        public IServiceProvider ServiceProvider { get; } = serviceProvider;
        public string? TenantIdOrName { get; set; }
        public bool Handled { get; set; }
    }
}
