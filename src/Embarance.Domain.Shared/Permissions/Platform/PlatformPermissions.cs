namespace Embarance.Permissions.Platform;

/// <summary>Platform (host) permissions: they never exist inside an organization.</summary>
public static class PlatformPermissions
{
    public const string GroupName = $"{EmbarancePermissions.Prefix}.Platform";

    /// <summary>Platform-wide settings, such as whether visitors may open organizations.</summary>
    public const string Settings = $"{GroupName}.Settings";

    /// <summary>The platform's overview: organizations, accounts and activity.</summary>
    public const string Overview = $"{GroupName}.Overview";

    /// <summary>Every organization with its numbers and members.</summary>
    public const string Organizations = $"{GroupName}.Organizations";

    /// <summary>Every account with its memberships.</summary>
    public const string Users = $"{GroupName}.Users";

    /// <summary>Disabling and enabling accounts.</summary>
    public const string UsersManage = $"{Users}.Manage";

    /// <summary>The pilot measurements across organizations.</summary>
    public const string Analytics = $"{GroupName}.Analytics";

    /// <summary>Opening any organization read-only, with the screens its members use.</summary>
    public const string VisitOrganizations = $"{GroupName}.VisitOrganizations";
}
