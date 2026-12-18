using System.Collections.Generic;
using System.Linq;
using Embarance.Enums;
using Embarance.Permissions.Reports;
using Embarance.Permissions.Roles;

namespace Embarance.Permissions.Platform;

/// <summary>
/// What the platform admin holds while visiting an organization: an auditor's read-only view (claims, documents,
/// downloads, the audit log) and the pilot report. Nothing that changes the organization's records.
/// </summary>
public static class PlatformVisitPermissions
{
    public static readonly IReadOnlySet<string> All = RolePermissionPresets.GetPermissions(EmbaranceRole.Auditor)
        .Append(ReportPermissions.Default)
        .ToHashSet();
}
