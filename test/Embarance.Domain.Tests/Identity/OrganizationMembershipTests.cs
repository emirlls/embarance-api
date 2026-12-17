using System;
using Embarance.Constants;
using Embarance.Enums;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Embarance.Identity;

public class OrganizationMembershipTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc);

    private static OrganizationMembership NewMembership(EmbaranceRole role = EmbaranceRole.ClaimsAdjuster)
        => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), role, Now);

    [Fact]
    public void A_new_membership_is_active_with_its_role()
    {
        var membership = NewMembership(EmbaranceRole.Auditor);

        (membership.Role, membership.IsActive, membership.JoinedAt).ShouldBe((EmbaranceRole.Auditor, true, Now));
        membership.IsAdmin.ShouldBeFalse();
        NewMembership(EmbaranceRole.TenantAdmin).IsAdmin.ShouldBeTrue();
    }

    [Fact]
    public void A_membership_needs_an_organization_a_user_and_a_known_role()
    {
        Should.Throw<ArgumentException>(() => new OrganizationMembership(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), EmbaranceRole.Auditor, Now));
        Should.Throw<ArgumentException>(() => new OrganizationMembership(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, EmbaranceRole.Auditor, Now));
        Should.Throw<BusinessException>(() => new OrganizationMembership(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), (EmbaranceRole)99, Now))
            .Code.ShouldBe(ExceptionCodes.Membership.InvalidRole);
        Should.Throw<BusinessException>(() => NewMembership().ChangeRole((EmbaranceRole)99))
            .Code.ShouldBe(ExceptionCodes.Membership.InvalidRole);
    }

    [Fact]
    public void A_deactivated_membership_comes_back_with_the_role_it_is_given()
    {
        var membership = NewMembership(EmbaranceRole.ClaimsManager);

        membership.Deactivate();
        membership.IsActive.ShouldBeFalse();
        membership.IsAdmin.ShouldBeFalse();

        membership.Activate(EmbaranceRole.DocumentOperator);
        (membership.IsActive, membership.Role).ShouldBe((true, EmbaranceRole.DocumentOperator));
    }
}
