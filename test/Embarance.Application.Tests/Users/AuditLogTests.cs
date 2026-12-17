using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Embarance.Claims;
using Embarance.Dtos.Audit;
using Embarance.Security;
using Embarance.Services.Audit;
using NSubstitute;
using NSubstitute.ClearExtensions;
using Shouldly;
using Volo.Abp.Auditing;
using Volo.Abp.AuditLogging;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Guids;
using Xunit;

namespace Embarance.Users;

public class AuditLogTests : EmbaranceApplicationTestBase
{
    private IAuditLogAppService AuditAppService => GetRequiredService<IAuditLogAppService>();
    private IAuditLogRepository Repository => GetRequiredService<IAuditLogRepository>();

    public AuditLogTests()
    {
        Repository.ClearSubstitute();
    }

    private static EntityChangeWithUsername Change(Guid claimId, string property, string? original, string? value, string user)
    {
        var info = new EntityChangeInfo
        {
            ChangeTime = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc),
            ChangeType = EntityChangeType.Updated,
            EntityId = claimId.ToString(),
            EntityTypeFullName = typeof(ClaimFile).FullName!,
            PropertyChanges =
            [
                new EntityPropertyChangeInfo
                {
                    PropertyName = property, OriginalValue = original, NewValue = value, PropertyTypeFullName = typeof(string).FullName!
                }
            ]
        };
        return new EntityChangeWithUsername
        {
            EntityChange = new EntityChange(SimpleGuidGenerator.Instance, Guid.NewGuid(), info, TestUsers.TenantA),
            UserName = user
        };
    }

    [Fact]
    public async Task A_claims_changes_list_who_changed_what_with_personal_values_masked()
    {
        var claim = await CreateClaimAsync();
        Repository.GetEntityChangesWithUsernameAsync(claim.Id.ToString(), typeof(ClaimFile).FullName!)
            .ReturnsForAnyArgs(call => (string)call[0] == claim.Id.ToString()
                ? [Change(claim.Id, nameof(ClaimFile.InsuredName), "\"Ayşe Yılmaz\"", "\"Ayşe Kaya\"", "ayse"),
                   Change(claim.Id, nameof(ClaimFile.Status), "1", "5", "mehmet")]
                : new List<EntityChangeWithUsername>());

        using (LoginAs(TestUsers.Auditor))
        {
            var changes = (await AuditAppService.GetClaimChangesAsync(claim.Id)).Items;

            changes.Count.ShouldBe(2);
            var name = changes.Single(c => c.UserName == "ayse").PropertyChanges.Single();
            name.PropertyName.ShouldBe(nameof(ClaimFile.InsuredName));
            changes.Single(c => c.UserName == "ayse").EntityType.ShouldBe(nameof(ClaimFile));
            name.NewValue.ShouldNotContain("Kaya");
            changes.Single(c => c.UserName == "mehmet").PropertyChanges.Single().NewValue.ShouldBe("5");
        }
    }

    [Fact]
    public async Task Only_auditors_and_tenant_admins_read_the_audit_log()
    {
        var claim = await CreateClaimAsync();

        using (LoginAs(TestUsers.Manager))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => AuditAppService.GetClaimChangesAsync(claim.Id));
            await Should.ThrowAsync<AbpAuthorizationException>(() => AuditAppService.GetListAsync(new AuditLogListInput()));
        }
    }

    [Fact]
    public async Task The_request_log_masks_national_ids_in_addresses()
    {
        Repository.GetListAsync().ReturnsForAnyArgs(
        [
            new AuditLog(Guid.NewGuid(), "Embarance", TestUsers.TenantA, null, TestUsers.Manager.Id, "ayse",
                new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc), 42, "10.0.0.1", null, null, "corr", "Mozilla", "GET",
                "/api/app/claims?filter=10000000146", (int)HttpStatusCode.OK, null, null, null, null, new ExtraPropertyDictionary(),
                [], [], null, null)
        ]);
        Repository.GetCountAsync().ReturnsForAnyArgs(1);

        using (LoginAs(TestUsers.Auditor))
        {
            var log = (await AuditAppService.GetListAsync(new AuditLogListInput())).Items.Single();

            log.Url.ShouldNotContain("10000000146");
            (log.UserName, log.HttpStatusCode, log.ExecutionDuration).ShouldBe(("ayse", (int?)200, 42));
        }
    }
}
