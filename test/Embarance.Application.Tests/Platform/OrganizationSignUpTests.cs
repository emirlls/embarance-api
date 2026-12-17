using System;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Dtos.Platform;
using Embarance.Fakes;
using Embarance.Security;
using Embarance.Services.Platform;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Identity;
using Volo.Abp.TenantManagement;
using Volo.Abp.Validation;
using Xunit;

namespace Embarance.Platform;

public class OrganizationSignUpTests : EmbaranceApplicationTestBase
{
    private IOrganizationSignUpAppService SignUp => GetRequiredService<IOrganizationSignUpAppService>();
    private IPlatformSettingsAppService PlatformSettings => GetRequiredService<IPlatformSettingsAppService>();
    private RecordingOrganizationProvisioner Provisioner => GetRequiredService<RecordingOrganizationProvisioner>();

    private IIdentityUserRepository Accounts => GetRequiredService<IIdentityUserRepository>();

    private static OrganizationSignUpDto Input(string code = "leylek-sigorta", string userName = "emir.leylek",
        string email = "emir.leylek@example.test") => new()
    {
        OrganizationCode = code,
        UserName = userName,
        EmailAddress = email,
        Password = "Guclu!Parola1"
    };

    [Fact]
    public async Task Sign_up_is_open_by_default()
    {
        (await SignUp.GetStatusAsync()).IsEnabled.ShouldBeTrue();
    }

    [Fact]
    public async Task Signing_up_opens_an_account_and_an_organization_it_administers()
    {
        var result = await SignUp.RegisterAsync(Input());

        var account = (await Accounts.FindByNormalizedUserNameAsync("EMIR.LEYLEK")).ShouldNotBeNull();
        (account.Email, account.TenantId).ShouldBe(("emir.leylek@example.test", (Guid?)null));
        Provisioner.Opened.ShouldHaveSingleItem().ShouldBe(("leylek-sigorta", account.Id));
        (result.OrganizationCode, result.UserName).ShouldBe(("leylek-sigorta", "emir.leylek"));
    }

    [Fact]
    public async Task A_user_name_or_e_mail_address_of_another_account_is_refused_as_a_conflict()
    {
        await SignUp.RegisterAsync(Input());

        (await Should.ThrowAsync<BusinessException>(() => SignUp.RegisterAsync(Input("baska-sigorta", email: "baska@example.test"))))
            .Code.ShouldBe(ExceptionCodes.Account.UserNameTaken);
        (await Should.ThrowAsync<BusinessException>(() => SignUp.RegisterAsync(Input("baska-sigorta", userName: "baska"))))
            .Code.ShouldBe(ExceptionCodes.Account.EmailTaken);
        Provisioner.Opened.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("em")]
    [InlineData("emir leylek")]
    [InlineData(".emir")]
    [InlineData("emir@leylek")]
    public async Task User_names_are_letters_digits_and_inner_dots_hyphens_or_underscores(string userName)
    {
        await Should.ThrowAsync<AbpValidationException>(() => SignUp.RegisterAsync(Input(userName: userName)));

        Provisioner.Opened.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Demo-Sigorta")]
    [InlineData("demo sigorta")]
    [InlineData("demo-şirket")]
    [InlineData("ab")]
    [InlineData("-demo")]
    [InlineData("demo-")]
    public async Task Organization_codes_are_lowercase_letters_digits_and_inner_hyphens(string code)
    {
        await Should.ThrowAsync<AbpValidationException>(() => SignUp.RegisterAsync(Input(code)));

        Provisioner.Opened.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("123")]
    [InlineData("kisaparola")]
    public async Task A_password_the_identity_rules_refuse_opens_nothing(string password)
    {
        var input = Input();
        input.Password = password;

        await Should.ThrowAsync<AbpIdentityResultException>(() => SignUp.RegisterAsync(input));

        Provisioner.Opened.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_code_already_in_use_is_refused_as_a_conflict()
    {
        GetRequiredService<ITenantRepository>()
            .FindByNameAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Substitute.For<Tenant>());

        var error = await Should.ThrowAsync<BusinessException>(() => SignUp.RegisterAsync(Input()));

        error.Code.ShouldBe(ExceptionCodes.SignUp.OrganizationCodeTaken);
        Provisioner.Opened.ShouldBeEmpty();
    }

    [Fact]
    public async Task When_the_platform_turns_sign_up_off_nobody_can_open_an_organization()
    {
        using (LoginAs(TestUsers.PlatformAdmin))
        {
            await PlatformSettings.UpdateAsync(new PlatformSettingsDto { IsOrganizationSignUpEnabled = false });
            (await PlatformSettings.GetAsync()).IsOrganizationSignUpEnabled.ShouldBeFalse();
        }

        (await SignUp.GetStatusAsync()).IsEnabled.ShouldBeFalse();
        var error = await Should.ThrowAsync<BusinessException>(() => SignUp.RegisterAsync(Input()));
        error.Code.ShouldBe(ExceptionCodes.SignUp.Disabled);
        Provisioner.Opened.ShouldBeEmpty();
    }

    [Fact]
    public async Task Only_the_platform_admin_changes_the_platform_settings()
    {
        using (LoginAs(TestUsers.Manager))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() =>
                PlatformSettings.UpdateAsync(new PlatformSettingsDto { IsOrganizationSignUpEnabled = false }));
        }

        await Should.ThrowAsync<AbpAuthorizationException>(() => PlatformSettings.GetAsync());
    }
}
