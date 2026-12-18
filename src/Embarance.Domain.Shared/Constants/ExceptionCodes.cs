namespace Embarance.Constants;

/// <summary>Business error codes; each one has a localized message in Localization/Embarance.</summary>
public static class ExceptionCodes
{
    public const string Namespace = "Embarance";

    public static class Tenant
    {
        public const string Required = $"{Namespace}:Tenant:Required";
    }

    public static class SignUp
    {
        public const string Disabled = $"{Namespace}:SignUp:Disabled";
        public const string OrganizationCodeTaken = $"{Namespace}:SignUp:OrganizationCodeTaken";
    }

    public static class Account
    {
        public const string UserNameTaken = $"{Namespace}:Account:UserNameTaken";
        public const string EmailTaken = $"{Namespace}:Account:EmailTaken";
        public const string NotFound = $"{Namespace}:Account:NotFound";
        public const string EmailNotRegistered = $"{Namespace}:Account:EmailNotRegistered";
        public const string ResetLinkRecentlySent = $"{Namespace}:Account:ResetLinkRecentlySent";
    }

    public static class Platform
    {
        public const string CannotDisableSelf = $"{Namespace}:Platform:CannotDisableSelf";
    }

    public static class Membership
    {
        public const string NotFound = $"{Namespace}:Membership:NotFound";
        public const string InvalidRole = $"{Namespace}:Membership:InvalidRole";
        public const string AlreadyMember = $"{Namespace}:Membership:AlreadyMember";
        public const string OwnMembership = $"{Namespace}:Membership:OwnMembership";
        public const string LastAdmin = $"{Namespace}:Membership:LastAdmin";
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
        public const string NotInReview = $"{Namespace}:Document:NotInReview";
        public const string ReviewIncomplete = $"{Namespace}:Document:ReviewIncomplete";
    }

    public static class FieldReview
    {
        public const string UnknownField = $"{Namespace}:FieldReview:UnknownField";
        public const string InvalidValue = $"{Namespace}:FieldReview:InvalidValue";
        public const string NothingToConfirm = $"{Namespace}:FieldReview:NothingToConfirm";
        public const string ReasonRequired = $"{Namespace}:FieldReview:ReasonRequired";
    }

    public static class Note
    {
        public const string NotFound = $"{Namespace}:Note:NotFound";
        public const string NotAuthor = $"{Namespace}:Note:NotAuthor";
    }

    public static class ClaimTask
    {
        public const string NotFound = $"{Namespace}:Task:NotFound";
        public const string AssigneeNotFound = $"{Namespace}:Task:AssigneeNotFound";
        public const string NotOpen = $"{Namespace}:Task:NotOpen";
    }

    public static class Finding
    {
        public const string NotFound = $"{Namespace}:Finding:NotFound";
        public const string NotActive = $"{Namespace}:Finding:NotActive";
        public const string ReasonRequired = $"{Namespace}:Finding:ReasonRequired";
        public const string InvalidRequirement = $"{Namespace}:Finding:InvalidRequirement";
    }
}
