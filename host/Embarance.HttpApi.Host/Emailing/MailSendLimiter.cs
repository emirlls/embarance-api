using System;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.Timing;

namespace Embarance.Emailing;

/// <summary>Limits for mails a visitor can trigger without signing in (Mail section).</summary>
public class MailSendLimitOptions
{
    /// <summary>Shortest time between two mails of one kind to the same account.</summary>
    public int CooldownSeconds { get; set; } = 120;

    /// <summary>Mails of one kind an account can receive in a day.</summary>
    public int PerUserPerDay { get; set; } = 5;

    /// <summary>All such mails in a day; the SMTP account's daily quota is shared with other sites.</summary>
    public int PerDay { get; set; } = 50;
}

/// <summary>
/// nginx limits requests per address; this limits the mails themselves, so many addresses together can neither
/// flood one inbox nor use up the provider's quota. The API runs as one instance, so the counters live in its
/// memory (a restart clears them, which only loosens the limits for that day). A refused mail is skipped silently:
/// the caller answers as it does for an unknown address.
/// </summary>
public class MailSendLimiter
{
    private const string KeyPrefix = "Embarance:mail";

    private readonly object _sync = new();
    private readonly IMemoryCache _cache;
    private readonly IClock _clock;
    private readonly MailSendLimitOptions _options;
    private readonly ILogger<MailSendLimiter> _logger;

    public MailSendLimiter(IMemoryCache cache, IClock clock, IOptions<MailSendLimitOptions> options, ILogger<MailSendLimiter> logger)
    {
        _cache = cache;
        _clock = clock;
        _options = options.Value;
        _logger = logger;
    }

    public bool TryAcquire(string kind, Guid userId)
    {
        var now = _clock.Now;
        var day = now.ToString("yyyyMMdd");
        var cooldownKey = $"{KeyPrefix}:{kind}:cooldown:{userId:N}";
        var userKey = $"{KeyPrefix}:{kind}:user:{userId:N}:{day}";
        var siteKey = $"{KeyPrefix}:site:{day}";

        lock (_sync)
        {
            if (_cache.TryGetValue(cooldownKey, out _))
            {
                return false;
            }

            var userCount = _cache.Get<int>(userKey);
            var siteCount = _cache.Get<int>(siteKey);
            if (userCount >= _options.PerUserPerDay)
            {
                return false;
            }

            if (siteCount >= _options.PerDay)
            {
                _logger.LogWarning("The daily limit of {Limit} {Kind} mails is reached; further requests are skipped.", _options.PerDay, kind);
                return false;
            }

            var endOfDay = TimeSpan.FromDays(1);
            _cache.Set(userKey, userCount + 1, endOfDay);
            _cache.Set(siteKey, siteCount + 1, endOfDay);
            if (_options.CooldownSeconds > 0)
            {
                _cache.Set(cooldownKey, true, TimeSpan.FromSeconds(_options.CooldownSeconds));
            }

            return true;
        }
    }
}
