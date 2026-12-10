using System.Net;
using Bridle.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;

namespace Bridle.IntegrationTests.Auth;

/// <summary>A browser that reloads while a refresh is in flight presents the old cookie again; it must not be signed out.</summary>
public sealed class RefreshGraceTests(ApiFactory factory) : IntegrationTest(factory)
{
    private HttpClient WithGrace() =>
        Factory.WithWebHostBuilder(builder => builder.UseSetting("Auth:RefreshReuseGraceSeconds", "30"))
            .CreateClient(new() { HandleCookies = false });

    [Fact]
    public async Task A_token_replayed_within_the_window_gets_a_fresh_session()
    {
        var client = WithGrace();
        var session = await client.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);
        var lost = await client.PostWithCookieAsync("/api/auth/refresh", session.RefreshCookie);
        var lostCookie = lost.SetCookie("bridle_rt")!.Split(';')[0];

        // The reload: the old cookie comes back because the new one never reached the browser.
        var replay = await client.PostWithCookieAsync("/api/auth/refresh", session.RefreshCookie);

        replay.Status.ShouldBe(HttpStatusCode.OK);
        var freshCookie = replay.SetCookie("bridle_rt")!.Split(';')[0];
        (await client.PostWithCookieAsync("/api/auth/refresh", freshCookie)).Status.ShouldBe(HttpStatusCode.OK);

        // The replacement that was never delivered is retired.
        (await client.PostWithCookieAsync("/api/auth/refresh", lostCookie)).Status.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task The_window_does_not_reopen_a_signed_out_session()
    {
        var client = WithGrace();
        var session = await client.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);
        var rotated = await client.PostWithCookieAsync("/api/auth/refresh", session.RefreshCookie);
        await client.PostWithCookieAsync("/api/auth/logout", rotated.SetCookie("bridle_rt")!.Split(';')[0]);

        var replay = await client.PostWithCookieAsync("/api/auth/refresh", session.RefreshCookie);

        replay.Status.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
