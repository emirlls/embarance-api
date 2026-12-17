namespace Embarance.Permissions.Platform;

/// <summary>Platform (host) permissions: they never exist inside an organization.</summary>
public static class PlatformPermissions
{
    public const string GroupName = $"{EmbarancePermissions.Prefix}.Platform";

    /// <summary>Platform-wide settings, such as whether visitors may open organizations.</summary>
    public const string Settings = $"{GroupName}.Settings";
}
