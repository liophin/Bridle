using System.Net;
using Bridle.IntegrationTests.Infrastructure;

namespace Bridle.IntegrationTests.Auth;

public sealed class ChangePasswordTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string NewPassword = "a-brand-new-password";

    [Fact]
    public async Task Changing_the_password_keeps_this_browser_signed_in_and_ends_every_other_session()
    {
        var thisBrowser = Anonymous();
        var session = await thisBrowser.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);
        thisBrowser.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);
        var otherBrowser = await Anonymous().LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        var changed = await thisBrowser.PostEnvelopeAsync("/api/auth/password",
            new { currentPassword = ApiFactory.AdminPassword, newPassword = NewPassword });

        changed.Status.ShouldBe(HttpStatusCode.OK);
        var newCookie = changed.SetCookie("bridle_rt")!.Split(';')[0];
        (await Anonymous().PostWithCookieAsync("/api/auth/refresh", newCookie)).Status.ShouldBe(HttpStatusCode.OK);
        (await Anonymous().PostWithCookieAsync("/api/auth/refresh", otherBrowser.RefreshCookie)).Status.ShouldBe(HttpStatusCode.Unauthorized);
        (await thisBrowser.GetEnvelopeAsync("/api/auth/me")).Status.ShouldBe(HttpStatusCode.Unauthorized);

        (await Anonymous().PostEnvelopeAsync("/api/auth/login", new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword }))
            .ErrorCode.ShouldBe("auth.invalid_credentials");
        (await Anonymous().PostEnvelopeAsync("/api/auth/login", new { email = ApiFactory.AdminEmail, password = NewPassword }))
            .Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task The_current_password_must_be_right()
    {
        var client = await AsAdminAsync();

        var response = await client.PostEnvelopeAsync("/api/auth/password", new { currentPassword = "wrong-one", newPassword = NewPassword });

        response.Status.ShouldBe(HttpStatusCode.BadRequest);
        response.ErrorCode.ShouldBe("auth.wrong_current_password");
    }

    [Fact]
    public async Task The_new_password_must_be_long_enough_and_different()
    {
        var client = await AsAdminAsync();

        var tooShort = await client.PostEnvelopeAsync("/api/auth/password", new { currentPassword = ApiFactory.AdminPassword, newPassword = "short" });
        tooShort.FieldCodes("newPassword").ShouldContain("validation.min_length");

        var same = await client.PostEnvelopeAsync("/api/auth/password",
            new { currentPassword = ApiFactory.AdminPassword, newPassword = ApiFactory.AdminPassword });
        same.FieldCodes("newPassword").ShouldContain("validation.password_unchanged");
    }

    [Fact]
    public async Task Changing_the_password_requires_a_session()
    {
        var response = await Anonymous().PostEnvelopeAsync("/api/auth/password", new { currentPassword = "x", newPassword = NewPassword });

        response.Status.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
