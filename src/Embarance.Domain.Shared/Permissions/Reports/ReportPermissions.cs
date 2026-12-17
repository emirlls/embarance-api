using Embarance.Constants;

namespace Embarance.Permissions.Reports;

public static class ReportPermissions
{
    public const string GroupName = $"{EmbarancePermissions.Prefix}.Reports";

    /// <summary>The tenant's pilot measures: processing times and rates, correction and false-positive rates.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";
}
