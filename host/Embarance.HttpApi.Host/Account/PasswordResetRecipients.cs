using System.Threading.Tasks;
using Embarance.Emailing;
using Volo.Abp.Identity;

namespace Embarance.Account;

/// <summary>Why a password reset link is not sent.</summary>
public enum PasswordResetRefusal
{
    /// <summary>No account uses the address.</summary>
    NotRegistered,

    /// <summary>The account got a link moments ago or too many today, or the site's daily mail limit is reached.</summary>
    RecentlySent
}

/// <param name="User">The account to send the link to; null when <paramref name="Refusal"/> says why not.</param>
public record PasswordResetRecipient(IdentityUser? User, PasswordResetRefusal? Refusal);

/// <summary>
/// Who gets a password reset link: the account with the address, unless it already got one moments ago or too many
/// today. "Forgot password" tells the visitor when no account uses the address (a product decision: the page then
/// reveals whether an address is registered; nginx limits how fast anyone can ask).
/// </summary>
public class PasswordResetRecipients
{
    private const string MailKind = "password-reset";

    private readonly IdentityUserManager _userManager;
    private readonly MailSendLimiter _limiter;

    public PasswordResetRecipients(IdentityUserManager userManager, MailSendLimiter limiter)
    {
        _userManager = userManager;
        _limiter = limiter;
    }

    public async Task<PasswordResetRecipient> FindAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return new PasswordResetRecipient(null, PasswordResetRefusal.NotRegistered);
        }

        return _limiter.TryAcquire(MailKind, user.Id)
            ? new PasswordResetRecipient(user, null)
            : new PasswordResetRecipient(null, PasswordResetRefusal.RecentlySent);
    }
}
