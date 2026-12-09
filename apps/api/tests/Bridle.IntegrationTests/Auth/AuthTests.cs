using System.Net;
using Bridle.IntegrationTests.Infrastructure;

namespace Bridle.IntegrationTests.Auth;

public sealed class AuthTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Login_returns_an_access_token_and_sets_an_http_only_refresh_cookie()
    {
        var response = await Anonymous().PostEnvelopeAsync("/api/auth/login",
            new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword });

        response.Status.ShouldBe(HttpStatusCode.OK);
        response.Success.ShouldBeTrue();
        response.Data.GetProperty("accessToken").GetString().ShouldNotBeNullOrWhiteSpace();
        response.Data.GetProperty("user").GetProperty("email").GetString().ShouldBe(ApiFactory.AdminEmail);
        response.Data.GetProperty("user").GetProperty("permissions").GetArrayLength().ShouldBeGreaterThan(0);

        var cookie = response.SetCookie("bridle_rt");
        cookie.ShouldNotBeNull();
        cookie.ShouldContain("httponly", Case.Insensitive);
        cookie.ShouldContain("samesite=strict", Case.Insensitive);
        cookie.ShouldContain("path=/api/auth", Case.Insensitive);
    }

    [Fact]
    public async Task Login_with_a_wrong_password_is_refused_without_saying_which_part_was_wrong()
    {
        var response = await Anonymous().PostEnvelopeAsync("/api/auth/login",
            new { email = ApiFactory.AdminEmail, password = "not-the-password" });

        response.Status.ShouldBe(HttpStatusCode.Unauthorized);
        response.ErrorCode.ShouldBe("auth.invalid_credentials");
    }

    [Fact]
    public async Task Login_with_an_unknown_email_gives_the_same_answer_as_a_wrong_password()
    {
        var response = await Anonymous().PostEnvelopeAsync("/api/auth/login",
            new { email = "nobody@example.test", password = "whatever-password" });

        response.Status.ShouldBe(HttpStatusCode.Unauthorized);
        response.ErrorCode.ShouldBe("auth.invalid_credentials");
    }

    [Fact]
    public async Task Login_validates_its_input_and_reports_codes_per_field()
    {
        var response = await Anonymous().PostEnvelopeAsync("/api/auth/login", new { email = "not-an-email", password = "" });

        response.Status.ShouldBe(HttpStatusCode.BadRequest);
        response.ErrorCode.ShouldBe("validation.failed");
        response.FieldCodes("email").ShouldContain("validation.email");
        response.FieldCodes("password").ShouldContain("validation.required");
    }

    [Fact]
    public async Task Me_requires_a_token_and_answers_with_the_envelope()
    {
        var response = await Anonymous().GetEnvelopeAsync("/api/auth/me");

        response.Status.ShouldBe(HttpStatusCode.Unauthorized);
        response.ErrorCode.ShouldBe("auth.unauthenticated");
    }

    [Fact]
    public async Task Me_returns_the_signed_in_user()
    {
        var client = await AsAdminAsync();

        var response = await client.GetEnvelopeAsync("/api/auth/me");

        response.Status.ShouldBe(HttpStatusCode.OK);
        response.Data.GetProperty("email").GetString().ShouldBe(ApiFactory.AdminEmail);
        response.Data.GetProperty("role").GetString().ShouldBe("Administrator");
    }

    [Fact]
    public async Task Refresh_rotates_the_refresh_token()
    {
        var client = Anonymous();
        var session = await client.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        var refreshed = await client.PostWithCookieAsync("/api/auth/refresh", session.RefreshCookie);

        refreshed.Status.ShouldBe(HttpStatusCode.OK);
        refreshed.Data.GetProperty("accessToken").GetString().ShouldNotBe(session.AccessToken);
        refreshed.SetCookie("bridle_rt")!.Split(';')[0].ShouldNotBe(session.RefreshCookie);
    }

    [Fact]
    public async Task Replaying_a_used_refresh_token_ends_the_whole_sign_in()
    {
        var client = Anonymous();
        var session = await client.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);
        var first = await client.PostWithCookieAsync("/api/auth/refresh", session.RefreshCookie);
        var rotatedCookie = first.SetCookie("bridle_rt")!.Split(';')[0];

        // The old token comes back: someone kept a copy of it.
        var replay = await client.PostWithCookieAsync("/api/auth/refresh", session.RefreshCookie);
        replay.Status.ShouldBe(HttpStatusCode.Unauthorized);
        replay.ErrorCode.ShouldBe("auth.invalid_refresh_token");

        // The legitimate holder of the newest token is signed out too.
        var afterReplay = await client.PostWithCookieAsync("/api/auth/refresh", rotatedCookie);
        afterReplay.Status.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_without_a_cookie_is_refused()
    {
        var response = await (await Anonymous().PostAsync(new Uri("/api/auth/refresh", UriKind.Relative), null, TestContext.Current.CancellationToken)).ReadEnvelopeAsync();

        response.Status.ShouldBe(HttpStatusCode.Unauthorized);
        response.ErrorCode.ShouldBe("auth.invalid_refresh_token");
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        var client = Anonymous();
        var session = await client.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        var logout = await client.PostWithCookieAsync("/api/auth/logout", session.RefreshCookie);
        logout.Status.ShouldBe(HttpStatusCode.NoContent);

        var refresh = await client.PostWithCookieAsync("/api/auth/refresh", session.RefreshCookie);
        refresh.Status.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
