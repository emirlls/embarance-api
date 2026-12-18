using System;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Dtos.Members;
using Embarance.Enums;
using Embarance.Fakes;
using Embarance.Identity;
using Embarance.Security;
using Embarance.Services.Members;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Identity;
using Xunit;

namespace Embarance.Members;

public class MemberTests : EmbaranceApplicationTestBase
{
    private IMemberAppService Members => GetRequiredService<IMemberAppService>();
    private RecordingPermissionGrantor Grants => GetRequiredService<RecordingPermissionGrantor>();
    private RecordingMemberMailer Mails => GetRequiredService<RecordingMemberMailer>();

    private async Task<MemberDto> MemberOfAsync(TestUser user)
        => (await Members.GetListAsync(new MemberListInput { MaxResultCount = 100 })).Items.Single(m => m.UserId == user.Id);

    [Fact]
    public async Task The_admin_sees_the_organizations_members_and_no_one_elses()
    {
        using (LoginAs(TestUsers.Admin))
        {
            var members = await Members.GetListAsync(new MemberListInput { MaxResultCount = 100 });

            members.Items.Select(m => m.UserId).ShouldBe(
                [TestUsers.Manager.Id, TestUsers.Adjuster.Id, TestUsers.Operator.Id, TestUsers.Auditor.Id, TestUsers.Admin.Id], ignoreOrder: true);
            members.Items.Single(m => m.UserId == TestUsers.Adjuster.Id).Role.ShouldBe(EmbaranceRole.ClaimsAdjuster);
            (await Members.GetListAsync(new MemberListInput { Filter = "MEHM" })).Items.ShouldHaveSingleItem().UserName.ShouldBe("mehmet");
        }
    }

    [Fact]
    public async Task A_new_account_joins_with_its_role_and_its_permissions()
    {
        using (LoginAs(TestUsers.Admin))
        {
            var member = await Members.CreateAccountAsync(new MemberAccountCreateDto
            {
                UserName = "selin", Email = "selin@example.test", Password = "Guclu!Parola1", Role = EmbaranceRole.DocumentOperator
            });

            (member.UserName, member.Role, member.IsActive).ShouldBe(("selin", EmbaranceRole.DocumentOperator, true));
            Grants.Grants[(TestUsers.TenantA, member.UserId)].ShouldBe(EmbaranceRole.DocumentOperator);
            (await GetRequiredService<IIdentityUserRepository>().FindAsync(member.UserId))!.TenantId.ShouldBeNull();
        }
    }

    [Fact]
    public async Task An_account_of_another_organization_joins_by_its_e_mail_address_and_keeps_its_first_membership()
    {
        using (LoginAs(TestUsers.Admin))
        {
            var member = await Members.AddAsync(new MemberAddDto { UserNameOrEmail = "elif@example.test", Role = EmbaranceRole.Auditor });

            (member.UserId, member.Role).ShouldBe((TestUsers.OtherTenantManager.Id, EmbaranceRole.Auditor));
            (await Should.ThrowAsync<BusinessException>(() =>
                    Members.AddAsync(new MemberAddDto { UserNameOrEmail = "elif", Role = EmbaranceRole.Auditor })))
                .Code.ShouldBe(ExceptionCodes.Membership.AlreadyMember);
            (await Should.ThrowAsync<BusinessException>(() =>
                    Members.AddAsync(new MemberAddDto { UserNameOrEmail = "yok@example.test", Role = EmbaranceRole.Auditor })))
                .Code.ShouldBe(ExceptionCodes.Account.NotFound);
        }

        using (LoginAs(TestUsers.OtherTenantAdmin))
        {
            (await MemberOfAsync(TestUsers.OtherTenantManager)).Role.ShouldBe(EmbaranceRole.ClaimsManager);
        }
    }

    [Fact]
    public async Task A_new_account_is_welcomed_by_e_mail_with_its_organization_role_and_who_added_it()
    {
        using (LoginAs(TestUsers.Admin))
        {
            var member = await Members.CreateAccountAsync(new MemberAccountCreateDto
            {
                UserName = "selin", Email = "selin@example.test", Password = "Guclu!Parola1", Role = EmbaranceRole.DocumentOperator
            });

            var welcome = Mails.Sent.ShouldHaveSingleItem();
            (welcome.UserId, welcome.Email, welcome.UserName, welcome.IsNewAccount).ShouldBe((member.UserId, "selin@example.test", "selin", true));
            (welcome.OrganizationId, welcome.Role, welcome.AddedBy).ShouldBe((TestUsers.TenantA, EmbaranceRole.DocumentOperator, "emir"));
        }
    }

    [Fact]
    public async Task An_existing_account_is_told_by_e_mail_that_it_joined_and_a_refused_add_sends_nothing()
    {
        using (LoginAs(TestUsers.Admin))
        {
            await Members.AddAsync(new MemberAddDto { UserNameOrEmail = "elif", Role = EmbaranceRole.Auditor });
            await Should.ThrowAsync<BusinessException>(() =>
                Members.AddAsync(new MemberAddDto { UserNameOrEmail = "elif", Role = EmbaranceRole.Auditor }));

            var welcome = Mails.Sent.ShouldHaveSingleItem();
            (welcome.UserId, welcome.Email, welcome.IsNewAccount, welcome.Role)
                .ShouldBe((TestUsers.OtherTenantManager.Id, "elif@example.test", false, EmbaranceRole.Auditor));
        }
    }

    [Fact]
    public async Task A_removed_member_loses_the_permissions_and_comes_back_with_a_new_role()
    {
        using (LoginAs(TestUsers.Admin))
        {
            var adjuster = await MemberOfAsync(TestUsers.Adjuster);

            (await Members.DeactivateAsync(adjuster.Id)).IsActive.ShouldBeFalse();
            Grants.Grants[(TestUsers.TenantA, TestUsers.Adjuster.Id)].ShouldBeNull();

            var back = await Members.ActivateAsync(adjuster.Id, new MemberRoleDto { Role = EmbaranceRole.Auditor });
            (back.IsActive, back.Role).ShouldBe((true, EmbaranceRole.Auditor));
            Grants.Grants[(TestUsers.TenantA, TestUsers.Adjuster.Id)].ShouldBe(EmbaranceRole.Auditor);
        }
    }

    [Fact]
    public async Task Nobody_changes_their_own_membership()
    {
        using (LoginAs(TestUsers.Admin))
        {
            var admin = await MemberOfAsync(TestUsers.Admin);

            (await Should.ThrowAsync<BusinessException>(() => Members.DeactivateAsync(admin.Id)))
                .Code.ShouldBe(ExceptionCodes.Membership.OwnMembership);
            (await Should.ThrowAsync<BusinessException>(() =>
                    Members.ChangeRoleAsync(admin.Id, new MemberRoleDto { Role = EmbaranceRole.Auditor })))
                .Code.ShouldBe(ExceptionCodes.Membership.OwnMembership);
        }
    }

    [Fact]
    public async Task The_last_admin_is_neither_demoted_nor_removed_but_one_of_two_admins_is()
    {
        var manager = GetRequiredService<MembershipManager>();
        var memberships = GetRequiredService<IOrganizationMembershipRepository>();
        using (LoginAs(TestUsers.Admin))
        {
            await WithUnitOfWorkAsync(async () =>
            {
                var admin = (await memberships.FindByUserAsync(TestUsers.Admin.Id))!;
                (await Should.ThrowAsync<BusinessException>(() =>
                        manager.ChangeRoleAsync(admin, EmbaranceRole.Auditor, TestUsers.Manager.Id)))
                    .Code.ShouldBe(ExceptionCodes.Membership.LastAdmin);
                (await Should.ThrowAsync<BusinessException>(() => manager.DeactivateAsync(admin, TestUsers.Manager.Id)))
                    .Code.ShouldBe(ExceptionCodes.Membership.LastAdmin);
            });

            var promoted = await Members.ChangeRoleAsync((await MemberOfAsync(TestUsers.Manager)).Id,
                new MemberRoleDto { Role = EmbaranceRole.TenantAdmin });
            promoted.Role.ShouldBe(EmbaranceRole.TenantAdmin);
            (await Members.ChangeRoleAsync(promoted.Id, new MemberRoleDto { Role = EmbaranceRole.ClaimsManager }))
                .Role.ShouldBe(EmbaranceRole.ClaimsManager);
        }
    }

    [Fact]
    public async Task Only_the_admin_manages_members()
    {
        using (LoginAs(TestUsers.Manager))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => Members.GetListAsync(new MemberListInput()));
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                Members.AddAsync(new MemberAddDto { UserNameOrEmail = "elif", Role = EmbaranceRole.Auditor }));
        }
    }
}
