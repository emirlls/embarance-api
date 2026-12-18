using System;
using System.Threading.Tasks;
using Embarance.Enums;

namespace Embarance.Services.Members;

/// <summary>
/// Tells an account that it became a member of an organization. Sending must not fail the caller: the membership
/// is already saved when the mail goes out.
/// </summary>
public interface IMemberMailer
{
    Task SendWelcomeAsync(MemberWelcome welcome);
}

/// <param name="IsNewAccount">The account was created with the membership, so its owner has never signed in.</param>
public record MemberWelcome(
    Guid UserId,
    string Email,
    string UserName,
    string? Name,
    string? OrganizationName,
    Guid OrganizationId,
    EmbaranceRole Role,
    string AddedBy,
    bool IsNewAccount);
