namespace Embarance.Constants;

/// <summary>Business error codes; each one has a localized message in Localization/Embarance.</summary>
public static class ExceptionCodes
{
    public const string Namespace = "Embarance";

    public static class Tenant
    {
        public const string Required = $"{Namespace}:Tenant:Required";
    }

    public static class Claim
    {
        public const string NotFound = $"{Namespace}:Claim:NotFound";
        public const string InvalidStatusTransition = $"{Namespace}:Claim:InvalidStatusTransition";
        public const string Closed = $"{Namespace}:Claim:Closed";
        public const string AssigneeNotFound = $"{Namespace}:Claim:AssigneeNotFound";
    }

    public static class Document
    {
        public const string NotFound = $"{Namespace}:Document:NotFound";
        public const string UnsupportedFileType = $"{Namespace}:Document:UnsupportedFileType";
        public const string EmptyFile = $"{Namespace}:Document:EmptyFile";
        public const string FileTooLarge = $"{Namespace}:Document:FileTooLarge";
        public const string DuplicateVersion = $"{Namespace}:Document:DuplicateVersion";
        public const string NotEditable = $"{Namespace}:Document:NotEditable";
        public const string ProcessingInProgress = $"{Namespace}:Document:ProcessingInProgress";
        public const string AnalysisNotFound = $"{Namespace}:Document:AnalysisNotFound";
    }

    public static class Finding
    {
        public const string NotFound = $"{Namespace}:Finding:NotFound";
        public const string NotActive = $"{Namespace}:Finding:NotActive";
        public const string ReasonRequired = $"{Namespace}:Finding:ReasonRequired";
        public const string InvalidRequirement = $"{Namespace}:Finding:InvalidRequirement";
    }
}
