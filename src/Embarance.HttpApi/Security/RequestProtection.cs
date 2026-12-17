using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Embarance.Security;

/// <summary>Per client address, per minute. Read from the "RequestLimits" section.</summary>
public class RequestLimitOptions
{
    public const string SectionName = "RequestLimits";

    /// <summary>Sign-in and token refresh attempts: slows password guessing.</summary>
    public int TokenPermitsPerMinute { get; set; } = 10;

    /// <summary>New documents and new versions: each one costs disk, OCR and model time.</summary>
    public int UploadPermitsPerMinute { get; set; } = 30;

    /// <summary>Opening organizations: each one is a tenant with its roles and administrator.</summary>
    public int SignUpPermitsPerMinute { get; set; } = 5;
}

/// <summary>
/// Request limits for the expensive and the guessable endpoints, and the security headers every response carries.
/// The limits are keyed by the client address, which behind the reverse proxy comes from the forwarded headers, so
/// they must run after <c>UseForwardedHeaders</c>.
/// </summary>
public static partial class RequestProtection
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);
    private const string ApiReferencePath = "/swagger";
    private const string SignUpPath = "/api/app/organization-sign-up";

    public static IServiceCollection AddEmbaranceRequestProtection(this IServiceCollection services, IConfiguration configuration)
    {
        var limits = configuration.GetSection(RequestLimitOptions.SectionName).Get<RequestLimitOptions>() ?? new RequestLimitOptions();

        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = ((int)Window.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                return default;
            };
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => LimitOf(context.Request) switch
            {
                LimitedRequest.Token => FixedWindow($"token:{ClientOf(context)}", limits.TokenPermitsPerMinute),
                LimitedRequest.Upload => FixedWindow($"upload:{ClientOf(context)}", limits.UploadPermitsPerMinute),
                LimitedRequest.SignUp => FixedWindow($"sign-up:{ClientOf(context)}", limits.SignUpPermitsPerMinute),
                _ => RateLimitPartition.GetNoLimiter(string.Empty)
            });
        });
    }

    public static IApplicationBuilder UseEmbaranceRequestProtection(this IApplicationBuilder app)
    {
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                AddSecurityHeaders(context);
                return System.Threading.Tasks.Task.CompletedTask;
            });
            return next();
        });
        return app.UseRateLimiter();
    }

    private static void AddSecurityHeaders(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "no-referrer";

        // The API answers JSON and files, never pages to render; the development API reference is the one page.
        if (!context.Request.Path.StartsWithSegments(ApiReferencePath))
        {
            headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
        }

        if (context.Request.IsHttps)
        {
            headers.StrictTransportSecurity = "max-age=31536000; includeSubDomains";
        }
    }

    private enum LimitedRequest
    {
        None,
        Token,
        Upload,
        SignUp
    }

    private static LimitedRequest LimitOf(HttpRequest request)
    {
        if (!HttpMethods.IsPost(request.Method))
        {
            return LimitedRequest.None;
        }

        var path = request.Path.Value ?? string.Empty;
        if (path.Equals("/connect/token", StringComparison.OrdinalIgnoreCase))
        {
            return LimitedRequest.Token;
        }

        if (path.TrimEnd('/').Equals(SignUpPath, StringComparison.OrdinalIgnoreCase))
        {
            return LimitedRequest.SignUp;
        }

        return UploadPath().IsMatch(path) ? LimitedRequest.Upload : LimitedRequest.None;
    }

    private static string ClientOf(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static RateLimitPartition<string> FixedWindow(string key, int permits)
        => RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = Window,
            QueueLimit = 0
        });

    [GeneratedRegex(@"^/api/app/(claims/[^/]+/documents|documents/[^/]+/versions)/?$", RegexOptions.IgnoreCase)]
    private static partial Regex UploadPath();
}
