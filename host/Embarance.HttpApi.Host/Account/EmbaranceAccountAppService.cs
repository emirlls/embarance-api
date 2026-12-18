using System.Threading.Tasks;
using Embarance.Emailing;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Volo.Abp.Account;
using Volo.Abp.Account.Emailing;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;

namespace Embarance.Account;

/// <summary>
/// ABP's account service, except that "forgot password" answers the same way for every address and sends at most
/// what the mail limits allow. The stock version fails with "no user with this e-mail", which tells anyone who has an
/// account.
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
        var user = await _recipients.FindAsync(input.Email);
        if (user is null)
        {
            return;
        }

        var resetToken = await UserManager.GeneratePasswordResetTokenAsync(user);
        await AccountEmailer.SendPasswordResetLinkAsync(user, resetToken, EmbaranceEmailing.AppName);
    }
}
