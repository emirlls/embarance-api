using Embarance.Constants;

namespace Embarance.Permissions.Claims;

public static class ClaimPermissions
{
    public const string GroupName = $"{EmbarancePermissions.Prefix}.Claims";

    /// <summary>See claim files; without <see cref="ViewAll"/> only the ones assigned to the user.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>See every claim file of the tenant.</summary>
    public const string ViewAll = $"{GroupName}.{PermissionTypes.ViewAll}";

    public const string Create = $"{GroupName}.{PermissionTypes.Create}";
    public const string Update = $"{GroupName}.{PermissionTypes.Update}";
    public const string Assign = $"{GroupName}.{PermissionTypes.Assign}";
    public const string ChangeStatus = $"{GroupName}.{PermissionTypes.ChangeStatus}";
}
