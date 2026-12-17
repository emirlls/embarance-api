using Embarance.Constants;

namespace Embarance.Permissions.Documents;

/// <summary>Documents of the claim files the user may see.</summary>
public static class DocumentPermissions
{
    public const string GroupName = $"{EmbarancePermissions.Prefix}.Documents";

    public const string Default = $"{GroupName}.{PermissionTypes.Default}";
    public const string Upload = $"{GroupName}.{PermissionTypes.Upload}";
    public const string Download = $"{GroupName}.{PermissionTypes.Download}";

    /// <summary>Correct the document category.</summary>
    public const string Classify = $"{GroupName}.{PermissionTypes.Classify}";

    public const string Reject = $"{GroupName}.{PermissionTypes.Reject}";
    public const string Archive = $"{GroupName}.{PermissionTypes.Archive}";

    /// <summary>Run text extraction again, e.g. after a failure.</summary>
    public const string Reprocess = $"{GroupName}.{PermissionTypes.Reprocess}";

    /// <summary>See highly sensitive extracted values (T.C. kimlik no) unmasked.</summary>
    public const string ViewSensitiveData = $"{GroupName}.{PermissionTypes.ViewSensitiveData}";

    /// <summary>Confirm, correct or reject extracted values and complete a document's review.</summary>
    public const string ReviewFields = $"{GroupName}.{PermissionTypes.ReviewFields}";
}
