using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Emailing;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Account;
using Volo.Abp.Account.Emailing;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;

namespace Embarance.Account;

/// <summary>
/// ABP's account service, except that "forgot password" sends at most what the mail limits allow and says why when it
/// sends nothing: no account uses the address, or a link went out moments ago.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IAccountAppService), typeof(AccountAppService))]
public class EmbaranceAccountAppService : AccountAppService
{
    private readonly PasswordResetRecipients _recipients;

    public EmbaranceAccountAppService(
        IdentityUserManager userManager,
        IIdentityRoleRepository roleRepository,
        IAccountEmailer accountEmailer,
        IdentitySecurityLogManager identitySecurityLogManager,
        IOptions<IdentityOptions> identityOptions,
        PasswordResetRecipients recipients
    ) : base(userManager, roleRepository, accountEmailer, identitySecurityLogManager, identityOptions)
    {
        _recipients = recipients;
    }

    public override async Task SendPasswordResetCodeAsync(SendPasswordResetCodeDto input)
    {
        var recipient = await _recipients.FindAsync(input.Email);
        var user = recipient.Refusal switch
        {
            PasswordResetRefusal.NotRegistered => throw new BusinessException(ExceptionCodes.Account.EmailNotRegistered),
            PasswordResetRefusal.RecentlySent => throw new BusinessException(ExceptionCodes.Account.ResetLinkRecentlySent),
            _ => recipient.User!
        };

        var resetToken = await UserManager.GeneratePasswordResetTokenAsync(user);
        await AccountEmailer.SendPasswordResetLinkAsync(user, resetToken, EmbaranceEmailing.AppName);
    }
}
