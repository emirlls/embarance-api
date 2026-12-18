using System.Threading.Tasks;
using Embarance.Emailing;
using Volo.Abp.Identity;

namespace Embarance.Account;

/// <summary>
/// Who gets a password reset link: the account with the address, unless it already got one moments ago or too
/// many today. Unknown addresses and refused requests look the same to the caller, so nobody can find out from
/// "forgot password" whether an address has an account.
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

    public async Task<IdentityUser?> FindAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        return user is not null && _limiter.TryAcquire(MailKind, user.Id) ? user : null;
    }
}
