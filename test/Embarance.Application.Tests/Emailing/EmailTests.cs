using System;
using System.Globalization;
using System.Threading.Tasks;
using Embarance.Account;
using Embarance.Enums;
using Embarance.Fakes;
using Embarance.Services.Members;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Account.Emailing;
using Volo.Abp.Localization;
using Volo.Abp.Testing;
using Xunit;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Embarance.Emailing;

public class EmailTests : AbpIntegratedTest<EmailTestModule>
{
    private RecordingEmailSender Mails => GetRequiredService<RecordingEmailSender>();

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) => options.UseAutofac();

    private static MemberWelcome Welcome(bool isNewAccount, string organization = "leylek-sigorta") => new(
        Guid.NewGuid(), "selin@example.test", "selin", "Selin", organization, Guid.NewGuid(),
        EmbaranceRole.DocumentOperator, "Emir Leylek", isNewAccount);

    [Fact]
    public async Task The_password_reset_mail_links_to_the_web_clients_reset_page_in_the_readers_language()
    {
        var user = new IdentityUser(Guid.NewGuid(), "selin", "selin@example.test");

        using (CultureHelper.Use(CultureInfo.GetCultureInfo("tr")))
        {
            await GetRequiredService<IAccountEmailer>().SendPasswordResetLinkAsync(user, "a+b/c=", "anything", "https://evil.test");
        }

        var mail = Mails.Sent.ShouldHaveSingleItem();
        mail.To.ShouldBe("selin@example.test");
        mail.Subject.ShouldBe("Embarance parolanızı sıfırlayın");
        mail.Body.ShouldContain($"{EmailTestModule.ClientUrl}/reset-password?userId={user.Id}&amp;resetToken=a%2Bb%2Fc%3D");
        mail.Body.ShouldContain("2 saat");
        mail.Body.ShouldNotContain("evil.test");
    }

    [Fact]
    public async Task A_new_account_is_welcomed_with_its_organization_role_and_the_sign_in_page()
    {
        using (CultureHelper.Use(CultureInfo.GetCultureInfo("tr")))
        {
            await GetRequiredService<IMemberMailer>().SendWelcomeAsync(Welcome(isNewAccount: true));
        }

        var mail = Mails.Sent.ShouldHaveSingleItem();
        mail.Subject.ShouldBe("leylek-sigorta organizasyonuna eklendiniz");
        mail.Body.ShouldContain("Emir Leylek");
        mail.Body.ShouldContain("Belge operatörü");
        mail.Body.ShouldContain("selin");
        mail.Body.ShouldContain($"{EmailTestModule.ClientUrl}/login");
        mail.Body.ShouldContain($"{EmailTestModule.ClientUrl}/forgot-password");
    }

    [Fact]
    public async Task An_existing_account_is_told_which_organization_it_joined_in_english_too()
    {
        using (CultureHelper.Use(CultureInfo.GetCultureInfo("en")))
        {
            await GetRequiredService<IMemberMailer>().SendWelcomeAsync(Welcome(isNewAccount: false));
        }

        var mail = Mails.Sent.ShouldHaveSingleItem();
        mail.Subject.ShouldBe("You were added to leylek-sigorta");
        mail.Body.ShouldContain("Document operator");
        mail.Body.ShouldNotContain("/forgot-password");
    }

    [Fact]
    public async Task Names_in_the_welcome_mail_are_written_as_text()
    {
        await GetRequiredService<IMemberMailer>().SendWelcomeAsync(Welcome(isNewAccount: false, organization: "<b>acme</b>"));

        Mails.Sent.ShouldHaveSingleItem().Body.ShouldContain("&lt;b&gt;acme&lt;/b&gt;");
    }

    [Fact]
    public async Task A_welcome_mail_that_cannot_be_sent_does_not_undo_the_membership()
    {
        Mails.Fails = true;

        await Should.NotThrowAsync(() => GetRequiredService<IMemberMailer>().SendWelcomeAsync(Welcome(isNewAccount: true)));
    }
}
