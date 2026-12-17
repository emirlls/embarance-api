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

    public const int UserNameMinLength = 3;
    public const int UserNameMaxLength = 64;

    /// <summary>
    /// User names chosen at sign-up: ASCII letters, digits and inner dots, hyphens or underscores. They are unique
    /// across the platform, so one account can sign in to every organization it belongs to.
    /// </summary>
    public const string UserNamePattern = "^[A-Za-z0-9](?:[A-Za-z0-9._-]*[A-Za-z0-9])?$";

    public const int NameMaxLength = 64;

    public const int PasswordMaxLength = 128;
    public const int EmailMaxLength = 256;
}
