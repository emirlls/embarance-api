using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Embarance.Enums;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Embarance.Identity;

public class MembershipPermissionSynchronizerTests
{
    [Fact]
    public async Task Every_active_member_gets_the_permissions_their_role_has_now()
    {
        var now = new DateTime(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc);
        var memberships = new List<OrganizationMembership>
        {
            new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), EmbaranceRole.TenantAdmin, now),
            new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), EmbaranceRole.Auditor, now)
        };
        var repository = Substitute.For<IOrganizationMembershipRepository>();
        repository.GetAllActiveAsync().ReturnsForAnyArgs(memberships);
        var grantor = Substitute.For<IMembershipPermissionGrantor>();

        var count = await new MembershipPermissionSynchronizer(repository, grantor).SyncAsync();

        count.ShouldBe(2);
        foreach (var membership in memberships)
        {
            await grantor.Received(1).GrantAsync(membership.TenantId!.Value, membership.UserId, membership.Role);
        }
    }
}
