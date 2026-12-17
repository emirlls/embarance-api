namespace Embarance.Tenancy;

public static class OrganizationConstants
{
    public const int CodeMinLength = 3;
    public const int CodeMaxLength = 64;

    /// <summary>
    /// Lowercase ASCII letters, digits and inner hyphens: the code is sent in a request header on every call, where
    /// spaces and non-ASCII letters do not travel safely.
    /// </summary>
    public const string CodePattern = "^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$";

    /// <summary>The registrant becomes the organization's administrator under this user name.</summary>
    public const string AdminUserName = "admin";

    public const int PasswordMaxLength = 128;
    public const int EmailMaxLength = 256;
}
