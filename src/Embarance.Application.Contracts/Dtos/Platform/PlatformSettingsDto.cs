namespace Embarance.Dtos.Platform;

public class PlatformSettingsDto
{
    /// <summary>Visitors may open their own organization; when off, only the platform admin opens organizations.</summary>
    public bool IsOrganizationSignUpEnabled { get; set; }
}
