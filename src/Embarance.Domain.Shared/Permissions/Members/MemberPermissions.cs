using Embarance.Constants;

namespace Embarance.Permissions.Members;

public static class MemberPermissions
{
    public const string GroupName = $"{EmbarancePermissions.Prefix}.Members";

    /// <summary>The organization's members with their roles.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Add accounts to the organization, change their roles, deactivate and reactivate them.</summary>
    public const string Manage = $"{GroupName}.Manage";
}
