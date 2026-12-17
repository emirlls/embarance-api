using Embarance.Constants;

namespace Embarance.Permissions.AuditLogs;

public static class AuditLogPermissions
{
    public const string GroupName = $"{EmbarancePermissions.Prefix}.AuditLogs";

    public const string Default = $"{GroupName}.{PermissionTypes.Default}";
}
