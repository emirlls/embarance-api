using Volo.Abp.Identity;

namespace Embarance.Services.Platform;

internal static class PersonName
{
    /// <summary>"Name Surname", or null when the account has neither.</summary>
    public static string? Of(IdentityUser user)
    {
        var name = $"{user.Name} {user.Surname}".Trim();
        return name.Length > 0 ? name : null;
    }
}
