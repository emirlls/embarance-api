using System;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Dtos.Claims;
using Embarance.Enums;
using Embarance.Security;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Validation;
using Xunit;

namespace Embarance.Claims;

public class ClaimFileAppServiceTests : EmbaranceApplicationTestBase
{
    [Fact]
    public async Task Create_hands_out_consecutive_claim_numbers_per_tenant()
    {
        var first = await CreateClaimAsync();
        var second = await CreateClaimAsync();
        var otherTenant = await CreateClaimAsync(TestUsers.OtherTenantManager);

        var year = DateTime.UtcNow.Year;
        first.ClaimNumber.ShouldBe($"CLM-{year}-000001");
        second.ClaimNumber.ShouldBe($"CLM-{year}-000002");
        otherTenant.ClaimNumber.ShouldBe($"CLM-{year}-000001");
        first.Status.ShouldBe(ClaimStatus.Draft);
        first.PlateNumber.ShouldBe("34ABC123");
    }

    [Fact]
    public async Task Creating_a_claim_needs_the_create_permission()
    {
        using (LoginAs(TestUsers.Adjuster))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => ClaimAppService.CreateAsync(new CreateClaimFileDto()));
        }
    }

    [Fact]
    public async Task Another_tenant_cannot_see_the_claim()
    {
        var claim = await CreateClaimAsync();

        using (LoginAs(TestUsers.OtherTenantManager))
        {
            (await Should.ThrowAsync<BusinessException>(() => ClaimAppService.GetAsync(claim.Id)))
                .Code.ShouldBe(ExceptionCodes.Claim.NotFound);
            (await ClaimAppService.GetListAsync(new ClaimFileListInput())).TotalCount.ShouldBe(0);
        }
    }

    [Fact]
    public async Task Status_changes_are_validated_and_written_to_the_timeline()
    {
        var claim = await CreateClaimAsync();

        using (LoginAs(TestUsers.Manager))
        {
            await ClaimAppService.ChangeStatusAsync(claim.Id, new ChangeClaimStatusDto { Status = ClaimStatus.Submitted, Note = "belgeler tamam" });

            (await Should.ThrowAsync<BusinessException>(() =>
                    ClaimAppService.ChangeStatusAsync(claim.Id, new ChangeClaimStatusDto { Status = ClaimStatus.Completed })))
                .Code.ShouldBe(ExceptionCodes.Claim.InvalidStatusTransition);

            var timeline = await ClaimAppService.GetTimelineAsync(claim.Id);
            timeline.Items.Select(i => i.ToStatus).ShouldBe([ClaimStatus.Draft, ClaimStatus.Submitted]);
            timeline.Items.ShouldAllBe(i => i.Type == TimelineEntryType.StatusChanged);
            timeline.Items.Last().Text.ShouldBe("belgeler tamam");
            timeline.Items.Last().UserId.ShouldBe(TestUsers.Manager.Id);
        }
    }

    [Fact]
    public async Task An_adjuster_sees_only_the_claims_assigned_to_them()
    {
        var assigned = await CreateClaimAsync();
        var unassigned = await CreateClaimAsync();
        using (LoginAs(TestUsers.Manager))
        {
            await ClaimAppService.AssignAsync(assigned.Id, new AssignClaimFileDto { UserId = TestUsers.Adjuster.Id });
        }

        using (LoginAs(TestUsers.Adjuster))
        {
            var list = await ClaimAppService.GetListAsync(new ClaimFileListInput());
            list.Items.ShouldHaveSingleItem().Id.ShouldBe(assigned.Id);
            (await Should.ThrowAsync<BusinessException>(() => ClaimAppService.GetAsync(unassigned.Id)))
                .Code.ShouldBe(ExceptionCodes.Claim.NotFound);
        }
    }

    [Fact]
    public async Task A_claim_cannot_be_assigned_to_a_user_of_another_tenant()
    {
        var claim = await CreateClaimAsync();

        using (LoginAs(TestUsers.Manager))
        {
            (await Should.ThrowAsync<BusinessException>(() =>
                    ClaimAppService.AssignAsync(claim.Id, new AssignClaimFileDto { UserId = TestUsers.OtherTenantManager.Id })))
                .Code.ShouldBe(ExceptionCodes.Claim.AssigneeNotFound);
        }
    }

    [Fact]
    public async Task The_list_finds_a_plate_however_it_is_typed()
    {
        await CreateClaimAsync(plate: "34 ABC 123");
        await CreateClaimAsync(plate: "06 ZZ 4567");

        using (LoginAs(TestUsers.Manager))
        {
            var result = await ClaimAppService.GetListAsync(new ClaimFileListInput { Filter = "34 abc" });

            result.Items.ShouldHaveSingleItem().PlateNumber.ShouldBe("34ABC123");
        }
    }

    [Fact]
    public async Task The_list_rejects_an_unknown_sort_field()
    {
        using (LoginAs(TestUsers.Manager))
        {
            await Should.ThrowAsync<AbpValidationException>(() =>
                ClaimAppService.GetListAsync(new ClaimFileListInput { Sorting = "TenantId; drop table" }));
        }
    }

    [Fact]
    public async Task The_list_sorts_by_an_allowed_field()
    {
        await CreateClaimAsync(plate: "34 A 1");
        await CreateClaimAsync(plate: "34 A 2");

        using (LoginAs(TestUsers.Manager))
        {
            var result = await ClaimAppService.GetListAsync(new ClaimFileListInput { Sorting = "claimNumber asc" });

            result.Items.Select(i => i.ClaimNumber).ShouldBeInOrder(SortDirection.Ascending);
        }
    }

    [Fact]
    public async Task Update_changes_the_details()
    {
        var claim = await CreateClaimAsync();

        using (LoginAs(TestUsers.Manager))
        {
            var updated = await ClaimAppService.UpdateAsync(claim.Id, new UpdateClaimFileDto
            {
                PolicyNumber = "POL-9", Priority = ClaimPriority.Urgent, IncidentLocation = "İstanbul"
            });

            updated.PolicyNumber.ShouldBe("POL-9");
            updated.Priority.ShouldBe(ClaimPriority.Urgent);
            updated.IncidentLocation.ShouldBe("İstanbul");
        }
    }
}
