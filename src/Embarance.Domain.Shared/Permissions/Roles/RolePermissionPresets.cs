using System;
using System.Collections.Generic;
using System.Linq;
using Embarance.Enums;
using Embarance.Permissions.AuditLogs;
using Embarance.Permissions.Claims;
using Embarance.Permissions.Documents;
using Embarance.Permissions.Reports;

namespace Embarance.Permissions.Roles;

/// <summary>
/// The permissions each tenant role grants. Roles only choose permissions; every check in the code is made by
/// permission name, so a tenant can still fine-tune a role later.
/// </summary>
public static class RolePermissionPresets
{
    /// <summary>ABP Identity permissions a tenant admin needs to invite, edit and disable users.</summary>
    public static readonly IReadOnlyList<string> IdentityUserManagementPermissions =
    [
        "AbpIdentity.Users",
        "AbpIdentity.Users.Create",
        "AbpIdentity.Users.Update",
        "AbpIdentity.Users.Update.ManageRoles",
        "AbpIdentity.Users.Delete",
        "AbpIdentity.Roles"
    ];

    public static readonly IReadOnlyList<string> AllEmbarancePermissions =
    [
        ClaimPermissions.Default, ClaimPermissions.ViewAll, ClaimPermissions.Create, ClaimPermissions.Update,
        ClaimPermissions.Assign, ClaimPermissions.ChangeStatus, ClaimPermissions.ReviewFindings, ClaimPermissions.ManageRequirements,
        ClaimPermissions.AddNotes, ClaimPermissions.ManageTasks,
        DocumentPermissions.Default, DocumentPermissions.Upload, DocumentPermissions.Download,
        DocumentPermissions.Classify, DocumentPermissions.Reject, DocumentPermissions.Archive,
        DocumentPermissions.Reprocess, DocumentPermissions.ViewSensitiveData, DocumentPermissions.ReviewFields,
        AuditLogPermissions.Default, ReportPermissions.Default
    ];

    private static readonly string[] AuditorPermissions =
    [
        ClaimPermissions.Default, ClaimPermissions.ViewAll,
        DocumentPermissions.Default, DocumentPermissions.Download,
        AuditLogPermissions.Default
    ];

    private static readonly string[] DocumentOperatorPermissions =
    [
        ClaimPermissions.Default, ClaimPermissions.ViewAll,
        DocumentPermissions.Default, DocumentPermissions.Download, DocumentPermissions.Upload,
        DocumentPermissions.Classify, DocumentPermissions.Reprocess, DocumentPermissions.ReviewFields,
        ClaimPermissions.AddNotes
    ];

    private static readonly string[] ClaimsAdjusterPermissions =
    [
        ClaimPermissions.Default, ClaimPermissions.Update, ClaimPermissions.ChangeStatus, ClaimPermissions.ReviewFindings,
        ClaimPermissions.AddNotes, ClaimPermissions.ManageTasks,
        DocumentPermissions.Default, DocumentPermissions.Download, DocumentPermissions.Upload,
        DocumentPermissions.Classify, DocumentPermissions.Reject, DocumentPermissions.Reprocess, DocumentPermissions.ReviewFields
    ];

    private static readonly string[] ClaimsManagerPermissions =
        AllEmbarancePermissions.Where(permission => permission != AuditLogPermissions.Default).ToArray();

    private static readonly string[] TenantAdminPermissions =
        [.. AllEmbarancePermissions, .. IdentityUserManagementPermissions];

    public static IReadOnlyCollection<string> GetPermissions(EmbaranceRole role) => role switch
    {
        EmbaranceRole.TenantAdmin => TenantAdminPermissions,
        EmbaranceRole.ClaimsManager => ClaimsManagerPermissions,
        EmbaranceRole.ClaimsAdjuster => ClaimsAdjusterPermissions,
        EmbaranceRole.DocumentOperator => DocumentOperatorPermissions,
        EmbaranceRole.Auditor => AuditorPermissions,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
    };
}
