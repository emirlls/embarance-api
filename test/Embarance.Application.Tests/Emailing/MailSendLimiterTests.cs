using System;
using Embarance.Fakes;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;
using Xunit;

namespace Embarance.Emailing;

public class MailSendLimiterTests
{
    private readonly TestClock _clock = new();

    private MailSendLimiter Limiter(int cooldownSeconds = 120, int perUserPerDay = 5, int perDay = 90) => new(
        new MemoryCache(new MemoryCacheOptions()),
        _clock,
        Options.Create(new MailSendLimitOptions { CooldownSeconds = cooldownSeconds, PerUserPerDay = perUserPerDay, PerDay = perDay }),
        NullLogger<MailSendLimiter>.Instance);

    [Fact]
    public void A_second_mail_to_the_same_user_waits_for_the_cooldown()
    {
        var limiter = Limiter();
        var user = Guid.NewGuid();

        limiter.TryAcquire("password-reset", user).ShouldBeTrue();
        limiter.TryAcquire("password-reset", user).ShouldBeFalse();
        limiter.TryAcquire("password-reset", Guid.NewGuid()).ShouldBeTrue();
    }

    [Fact]
    public void A_user_gets_a_limited_number_of_mails_a_day()
    {
        var limiter = Limiter(cooldownSeconds: 0, perUserPerDay: 2);
        var user = Guid.NewGuid();

        limiter.TryAcquire("password-reset", user).ShouldBeTrue();
        limiter.TryAcquire("password-reset", user).ShouldBeTrue();
        limiter.TryAcquire("password-reset", user).ShouldBeFalse();
    }

    [Fact]
    public void All_mails_of_a_day_stay_under_the_site_quota()
    {
        var limiter = Limiter(perDay: 2);

        limiter.TryAcquire("password-reset", Guid.NewGuid()).ShouldBeTrue();
        limiter.TryAcquire("password-reset", Guid.NewGuid()).ShouldBeTrue();
        limiter.TryAcquire("password-reset", Guid.NewGuid()).ShouldBeFalse();
    }

    [Fact]
    public void A_refused_mail_does_not_use_up_the_quota()
    {
        var limiter = Limiter(perDay: 2);
        var user = Guid.NewGuid();

        limiter.TryAcquire("password-reset", user).ShouldBeTrue();
        limiter.TryAcquire("password-reset", user).ShouldBeFalse();
        limiter.TryAcquire("password-reset", Guid.NewGuid()).ShouldBeTrue();
    }
}
