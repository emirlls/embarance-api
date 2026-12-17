namespace Embarance.Settings;

public static class EmbaranceSettings
{
    private const string Prefix = "Embarance";

    /// <summary>Whether visitors may open their own organization; platform-wide, on by default.</summary>
    public const string OrganizationSignUpEnabled = $"{Prefix}.OrganizationSignUp.IsEnabled";
}
