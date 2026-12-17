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

    /// <summary>Confirm or dismiss findings (missing items, differences) of the claims the user may see.</summary>
    public const string ReviewFindings = $"{GroupName}.{PermissionTypes.ReviewFindings}";

    /// <summary>Change the tenant's checklist of required documents and fields.</summary>
    public const string ManageRequirements = $"{GroupName}.{PermissionTypes.ManageRequirements}";

    /// <summary>Write notes on the claims the user may see (and delete their own).</summary>
    public const string AddNotes = $"{GroupName}.{PermissionTypes.AddNotes}";

    /// <summary>Create, change, complete and cancel tasks of the claims the user may see.</summary>
    public const string ManageTasks = $"{GroupName}.{PermissionTypes.ManageTasks}";
}
