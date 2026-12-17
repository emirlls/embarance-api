using System.Linq;
using Embarance.Enums;
using Embarance.Permissions.AuditLogs;
using Embarance.Permissions.Claims;
using Embarance.Permissions.Documents;
using Embarance.Permissions.Roles;
using Shouldly;
using Xunit;

namespace Embarance.Permissions;

public class RolePermissionPresetsTests
{
    [Fact]
    public void Tenant_admin_gets_every_embarance_permission()
    {
        var permissions = RolePermissionPresets.GetPermissions(EmbaranceRole.TenantAdmin);

        RolePermissionPresets.AllEmbarancePermissions.ShouldAllBe(p => permissions.Contains(p));
    }

    [Fact]
    public void Tenant_admin_manages_the_tenant_users()
    {
        RolePermissionPresets.GetPermissions(EmbaranceRole.TenantAdmin)
            .ShouldContain(RolePermissionPresets.IdentityUserManagementPermissions.First());
    }

    [Fact]
    public void Auditor_is_read_only()
    {
        var permissions = RolePermissionPresets.GetPermissions(EmbaranceRole.Auditor);

        permissions.ShouldBe(
        [
            ClaimPermissions.Default, ClaimPermissions.ViewAll,
            DocumentPermissions.Default, DocumentPermissions.Download,
            AuditLogPermissions.Default
        ], ignoreOrder: true);
    }

    [Fact]
    public void Adjuster_sees_only_assigned_claims_and_cannot_assign()
    {
        var permissions = RolePermissionPresets.GetPermissions(EmbaranceRole.ClaimsAdjuster);

        permissions.ShouldContain(ClaimPermissions.ChangeStatus);
        permissions.ShouldNotContain(ClaimPermissions.ViewAll);
        permissions.ShouldNotContain(ClaimPermissions.Assign);
    }

    [Fact]
    public void Document_operator_handles_documents_but_not_the_claim_workflow()
    {
        var permissions = RolePermissionPresets.GetPermissions(EmbaranceRole.DocumentOperator);

        permissions.ShouldContain(DocumentPermissions.Upload);
        permissions.ShouldContain(DocumentPermissions.Classify);
        permissions.ShouldNotContain(ClaimPermissions.ChangeStatus);
    }

    [Theory]
    [InlineData(EmbaranceRole.TenantAdmin)]
    [InlineData(EmbaranceRole.ClaimsManager)]
    [InlineData(EmbaranceRole.ClaimsAdjuster)]
    [InlineData(EmbaranceRole.DocumentOperator)]
    [InlineData(EmbaranceRole.Auditor)]
    public void Every_role_can_open_claims(EmbaranceRole role)
    {
        RolePermissionPresets.GetPermissions(role).ShouldContain(ClaimPermissions.Default);
    }

    [Fact]
    public void Adjusters_review_fields_write_notes_and_manage_tasks_and_operators_review_fields()
    {
        var adjuster = RolePermissionPresets.GetPermissions(EmbaranceRole.ClaimsAdjuster);
        new[] { DocumentPermissions.ReviewFields, ClaimPermissions.AddNotes, ClaimPermissions.ManageTasks }
            .ShouldAllBe(p => adjuster.Contains(p));
        RolePermissionPresets.GetPermissions(EmbaranceRole.DocumentOperator).ShouldContain(DocumentPermissions.ReviewFields);
    }
}
