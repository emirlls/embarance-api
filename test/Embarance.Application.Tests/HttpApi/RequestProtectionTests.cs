using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Embarance.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Embarance.HttpApi;

public class RequestProtectionTests
{
    private const string ClientHeader = "X-Test-Client";

    /// <summary>A bare host with the API's request protection; the test header stands in for the client address.</summary>
    private static async Task<HttpClient> StartAsync(int tokenPermits = 2, int uploadPermits = 2, int signUpPermits = 2)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new System.Collections.Generic.Dictionary<string, string?>
        {
            ["RequestLimits:TokenPermitsPerMinute"] = tokenPermits.ToString(),
            ["RequestLimits:UploadPermitsPerMinute"] = uploadPermits.ToString(),
            ["RequestLimits:SignUpPermitsPerMinute"] = signUpPermits.ToString()
        });
        builder.Services.AddEmbaranceRequestProtection(builder.Configuration);

        var app = builder.Build();
        app.Use((context, next) =>
        {
            if (context.Request.Headers.TryGetValue(ClientHeader, out var client))
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(client!);
            }

            return next();
        });
        app.UseEmbaranceRequestProtection();
        app.Run(context => context.Response.WriteAsync("ok"));
        await app.StartAsync();
        return app.GetTestClient();
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string path, string ip = "10.0.0.1")
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add(ClientHeader, ip);
        return client.SendAsync(request);
    }

    [Fact]
    public async Task Sign_in_attempts_beyond_the_limit_are_refused_with_too_many_requests()
    {
        var client = await StartAsync(tokenPermits: 2);

        (await PostAsync(client, "/connect/token")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await PostAsync(client, "/connect/token")).StatusCode.ShouldBe(HttpStatusCode.OK);
        var refused = await PostAsync(client, "/connect/token");

        refused.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        refused.Headers.RetryAfter.ShouldNotBeNull();
    }

    [Fact]
    public async Task Each_client_address_has_its_own_budget()
    {
        var client = await StartAsync(tokenPermits: 1);

        (await PostAsync(client, "/connect/token", "10.0.0.1")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await PostAsync(client, "/connect/token", "10.0.0.1")).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await PostAsync(client, "/connect/token", "10.0.0.2")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Document_and_version_uploads_share_the_upload_limit()
    {
        var client = await StartAsync(uploadPermits: 2);
        var claimId = Guid.NewGuid();
        var documentId = Guid.NewGuid();

        (await PostAsync(client, $"/api/app/claims/{claimId}/documents")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await PostAsync(client, $"/api/app/documents/{documentId}/versions")).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await PostAsync(client, $"/api/app/claims/{claimId}/documents")).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Organization_sign_ups_beyond_the_limit_are_refused()
    {
        var client = await StartAsync(tokenPermits: 5, signUpPermits: 1);

        (await PostAsync(client, "/api/app/organization-sign-up")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await PostAsync(client, "/api/app/organization-sign-up")).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await PostAsync(client, "/connect/token")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Other_requests_are_not_limited()
    {
        var client = await StartAsync(tokenPermits: 1, uploadPermits: 1);
        var documentId = Guid.NewGuid();

        for (var i = 0; i < 5; i++)
        {
            (await PostAsync(client, $"/api/app/documents/{documentId}/reprocess")).StatusCode.ShouldBe(HttpStatusCode.OK);
            (await client.GetAsync($"/api/app/claims/{Guid.NewGuid()}/documents")).StatusCode.ShouldBe(HttpStatusCode.OK);
            (await client.GetAsync("/api/app/organization-sign-up/status")).StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Fact]
    public async Task Every_response_carries_the_security_headers()
    {
        var client = await StartAsync();

        var response = await client.GetAsync("/api/app/claims");

        response.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
        response.Headers.GetValues("X-Frame-Options").ShouldBe(["DENY"]);
        response.Headers.GetValues("Referrer-Policy").ShouldBe(["no-referrer"]);
        response.Headers.GetValues("Content-Security-Policy").ShouldBe(["default-src 'none'; frame-ancestors 'none'"]);
        response.Headers.Contains("Strict-Transport-Security").ShouldBeFalse();
    }

    [Fact]
    public async Task Https_responses_also_ask_browsers_to_stay_on_https()
    {
        var client = await StartAsync();
        client.BaseAddress = new Uri("https://localhost");

        var response = await client.GetAsync("/api/app/claims");

        response.Headers.GetValues("Strict-Transport-Security").ShouldBe(["max-age=31536000; includeSubDomains"]);
    }

    [Fact]
    public async Task The_development_api_reference_keeps_its_page()
    {
        var client = await StartAsync();

        var response = await client.GetAsync("/swagger/index.html");

        response.Headers.Contains("Content-Security-Policy").ShouldBeFalse();
    }
}

public class InternalNetworkTests
{
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("10.4.0.7")]
    [InlineData("172.18.0.3")]
    [InlineData("192.168.1.20")]
    [InlineData("::ffff:172.18.0.3")]
    [InlineData("fd00::5")]
    public void Loopback_and_private_addresses_are_internal(string address)
        => Embarance.Security.InternalNetwork.Contains(System.Net.IPAddress.Parse(address)).ShouldBeTrue();

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("172.32.0.1")]
    [InlineData("2a00:1450::1")]
    [InlineData("::ffff:8.8.8.8")]
    public void Public_addresses_are_not(string address)
        => Embarance.Security.InternalNetwork.Contains(System.Net.IPAddress.Parse(address)).ShouldBeFalse();

    [Fact]
    public void An_unknown_address_is_not_internal()
        => Embarance.Security.InternalNetwork.Contains(null).ShouldBeFalse();
}
