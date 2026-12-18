using System.Threading.Tasks;
using Embarance.Emailing;
using Embarance.Fakes;
using Embarance.Security;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;
using Volo.Abp.Identity;
using Xunit;

namespace Embarance.Account;

public class PasswordResetRecipientTests : EmbaranceApplicationTestBase
{
    private PasswordResetRecipients Recipients() => new(
        GetRequiredService<IdentityUserManager>(),
        new MailSendLimiter(
            new MemoryCache(new MemoryCacheOptions()),
            new TestClock(),
            Options.Create(new MailSendLimitOptions()),
            NullLogger<MailSendLimiter>.Instance));

    [Fact]
    public async Task The_account_with_the_address_receives_the_link()
    {
        (await Recipients().FindAsync("ELIF@example.test"))!.Id.ShouldBe(TestUsers.OtherTenantManager.Id);
    }

    [Fact]
    public async Task An_unknown_address_gets_no_mail_and_no_error()
    {
        (await Recipients().FindAsync("yok@example.test")).ShouldBeNull();
    }

    [Fact]
    public async Task Repeated_requests_for_the_same_account_wait_for_the_cooldown()
    {
        var recipients = Recipients();

        (await recipients.FindAsync("elif@example.test")).ShouldNotBeNull();
        (await recipients.FindAsync("elif@example.test")).ShouldBeNull();
    }
}
