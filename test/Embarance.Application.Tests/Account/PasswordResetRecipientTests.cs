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
        var recipient = await Recipients().FindAsync("ELIF@example.test");

        recipient.User!.Id.ShouldBe(TestUsers.OtherTenantManager.Id);
        recipient.Refusal.ShouldBeNull();
    }

    [Fact]
    public async Task An_unknown_address_is_told_it_has_no_account()
    {
        var recipient = await Recipients().FindAsync("yok@example.test");

        recipient.User.ShouldBeNull();
        recipient.Refusal.ShouldBe(PasswordResetRefusal.NotRegistered);
    }

    [Fact]
    public async Task Repeated_requests_for_the_same_account_are_told_a_link_was_just_sent()
    {
        var recipients = Recipients();

        (await recipients.FindAsync("elif@example.test")).User.ShouldNotBeNull();
        var second = await recipients.FindAsync("elif@example.test");

        second.User.ShouldBeNull();
        second.Refusal.ShouldBe(PasswordResetRefusal.RecentlySent);
    }
}
