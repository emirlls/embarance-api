using System.Collections.Generic;
using System.Linq;
using System.Net;
using Embarance.Constants;
using Volo.Abp.Reflection;

namespace Embarance.ExceptionHandling;

/// <summary>
/// HTTP status of every business error code. ABP answers unmapped business errors with 403, which would read as an
/// authorization failure, so every code is listed here and anything not overridden is a 400.
/// </summary>
public static class EmbaranceHttpStatusCodes
{
    private static readonly IReadOnlyDictionary<string, HttpStatusCode> Overrides = new Dictionary<string, HttpStatusCode>
    {
        // Unknown records and records outside the caller's tenant or assignment, which are not revealed.
        [ExceptionCodes.Claim.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.Document.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.Document.AnalysisNotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.Finding.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.Finding.NotActive] = HttpStatusCode.Conflict,
        [ExceptionCodes.Finding.ReasonRequired] = HttpStatusCode.BadRequest,
        [ExceptionCodes.Finding.InvalidRequirement] = HttpStatusCode.BadRequest,
        [ExceptionCodes.Note.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.ClaimTask.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.Note.NotAuthor] = HttpStatusCode.Forbidden,
        [ExceptionCodes.Membership.NotFound] = HttpStatusCode.NotFound,
        [ExceptionCodes.Account.NotFound] = HttpStatusCode.NotFound,
        // Forgot password: the form shows these next to the address.
        [ExceptionCodes.Account.EmailNotRegistered] = HttpStatusCode.BadRequest,
        [ExceptionCodes.Account.ResetLinkRecentlySent] = HttpStatusCode.BadRequest,
        // Accounts are unique across the platform; memberships keep an administrator and are not one's own to change.
        [ExceptionCodes.Account.UserNameTaken] = HttpStatusCode.Conflict,
        [ExceptionCodes.Account.EmailTaken] = HttpStatusCode.Conflict,
        [ExceptionCodes.Membership.AlreadyMember] = HttpStatusCode.Conflict,
        [ExceptionCodes.Membership.OwnMembership] = HttpStatusCode.Conflict,
        [ExceptionCodes.Platform.CannotDisableSelf] = HttpStatusCode.Conflict,
        [ExceptionCodes.Membership.LastAdmin] = HttpStatusCode.Conflict,

        // Opening an organization: closed by the platform, or the code is someone else's.
        [ExceptionCodes.SignUp.Disabled] = HttpStatusCode.Forbidden,
        [ExceptionCodes.SignUp.OrganizationCodeTaken] = HttpStatusCode.Conflict,

        // Valid requests that conflict with the current state.
        [ExceptionCodes.Claim.InvalidStatusTransition] = HttpStatusCode.Conflict,
        [ExceptionCodes.Claim.Closed] = HttpStatusCode.Conflict,
        [ExceptionCodes.Document.DuplicateVersion] = HttpStatusCode.Conflict,
        [ExceptionCodes.Document.NotEditable] = HttpStatusCode.Conflict,
        [ExceptionCodes.Document.ProcessingInProgress] = HttpStatusCode.Conflict,
        [ExceptionCodes.Document.NotInReview] = HttpStatusCode.Conflict,
        [ExceptionCodes.Document.ReviewIncomplete] = HttpStatusCode.Conflict,
        [ExceptionCodes.ClaimTask.NotOpen] = HttpStatusCode.Conflict,

        // Files the platform does not accept.
        [ExceptionCodes.Document.UnsupportedFileType] = HttpStatusCode.UnsupportedMediaType,
        [ExceptionCodes.Document.FileTooLarge] = HttpStatusCode.RequestEntityTooLarge
    };

    public static IReadOnlyDictionary<string, HttpStatusCode> All { get; } =
        ReflectionHelper.GetPublicConstantsRecursively(typeof(ExceptionCodes))
            .Where(code => code != ExceptionCodes.Namespace)
            .Distinct()
            .ToDictionary(code => code, code => Overrides.GetValueOrDefault(code, HttpStatusCode.BadRequest));
}
