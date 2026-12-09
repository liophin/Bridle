using System.Net;
using Bridle.Application.Common.Authorization;
using Bridle.IntegrationTests.Infrastructure;

namespace Bridle.IntegrationTests.Identity;

public sealed class UsersTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Password = "a-long-enough-password";

    private static async Task<Guid> RoleIdAsync(HttpClient admin, string name)
    {
        var roles = await admin.GetEnvelopeAsync("/api/roles?pageSize=100");
        return roles.Data.GetProperty("items").EnumerateArray()
            .Single(role => role.GetProperty("name").GetString() == name)
            .GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreateRoleAsync(HttpClient admin, string name, params string[] permissions)
    {
        var created = await admin.PostEnvelopeAsync("/api/roles", new { name, permissions });
        created.Status.ShouldBe(HttpStatusCode.Created);
        return created.Data.GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreateUserAsync(HttpClient admin, string email, Guid roleId)
    {
        var created = await admin.PostEnvelopeAsync("/api/users", new { email, displayName = "Someone", password = Password, roleId });
        created.Status.ShouldBe(HttpStatusCode.Created);
        return created.Data.GetProperty("id").GetGuid();
    }

    private async Task<HttpClient> SignedInAsync(string email)
    {
        var client = Anonymous();
        var session = await client.LoginAsync(email, Password);
        client.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);
        return client;
    }

    [Fact]
    public async Task An_administrator_creates_a_user_who_can_then_sign_in()
    {
        var admin = await AsAdminAsync();
        var roleId = await CreateRoleAsync(admin, "Editors", Permissions.Notes.Read, Permissions.Notes.Write);

        var created = await admin.PostEnvelopeAsync("/api/users",
            new { email = "  Editor@Example.test ", displayName = "Ed", password = Password, roleId });

        created.Status.ShouldBe(HttpStatusCode.Created);
        created.Data.GetProperty("email").GetString().ShouldBe("editor@example.test");
        created.Data.GetProperty("roleName").GetString().ShouldBe("Editors");
        created.Data.GetProperty("isActive").GetBoolean().ShouldBeTrue();
        created.Data.TryGetProperty("passwordHash", out _).ShouldBeFalse();

        var editor = await SignedInAsync("editor@example.test");
        (await editor.GetEnvelopeAsync("/api/notes")).Status.ShouldBe(HttpStatusCode.OK);
        (await editor.GetEnvelopeAsync("/api/users")).Status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Creating_a_user_validates_the_input()
    {
        var admin = await AsAdminAsync();

        var response = await admin.PostEnvelopeAsync("/api/users",
            new { email = "not-an-email", displayName = "", password = "short", roleId = Guid.Empty });

        response.Status.ShouldBe(HttpStatusCode.BadRequest);
        response.FieldCodes("email").ShouldContain("validation.email");
        response.FieldCodes("displayName").ShouldContain("validation.required");
        response.FieldCodes("password").ShouldContain("validation.min_length");
        response.FieldCodes("roleId").ShouldContain("validation.required");
    }

    [Fact]
    public async Task Emails_are_unique_and_roles_must_exist()
    {
        var admin = await AsAdminAsync();
        var roleId = await RoleIdAsync(admin, "Administrator");

        var duplicate = await admin.PostEnvelopeAsync("/api/users",
            new { email = ApiFactory.AdminEmail, displayName = "Copy", password = Password, roleId });
        duplicate.Status.ShouldBe(HttpStatusCode.Conflict);
        duplicate.ErrorCode.ShouldBe("users.duplicate_email");

        var unknownRole = await admin.PostEnvelopeAsync("/api/users",
            new { email = "new@example.test", displayName = "New", password = Password, roleId = Guid.NewGuid() });
        unknownRole.Status.ShouldBe(HttpStatusCode.BadRequest);
        unknownRole.ErrorCode.ShouldBe("users.role_not_found");
    }

    [Fact]
    public async Task The_list_searches_and_filters()
    {
        var admin = await AsAdminAsync();
        var roleId = await CreateRoleAsync(admin, "Readers", Permissions.Notes.Read);
        await CreateUserAsync(admin, "alice@example.test", roleId);
        var bob = await CreateUserAsync(admin, "bob@example.test", roleId);
        await admin.PutEnvelopeAsync($"/api/users/{bob}/active", new { isActive = false });

        var search = await admin.GetEnvelopeAsync("/api/users?search=ALICE");
        search.Data.GetProperty("totalCount").GetInt32().ShouldBe(1);

        var inactive = await admin.GetEnvelopeAsync("/api/users?isActive=false");
        inactive.Data.GetProperty("items").EnumerateArray().Single().GetProperty("email").GetString().ShouldBe("bob@example.test");

        var byRole = await admin.GetEnvelopeAsync($"/api/users?roleId={roleId}");
        byRole.Data.GetProperty("totalCount").GetInt32().ShouldBe(2);
    }

    [Fact]
    public async Task Changing_a_role_takes_effect_on_the_next_request()
    {
        var admin = await AsAdminAsync();
        var readers = await CreateRoleAsync(admin, "Readers", Permissions.Notes.Read);
        var writers = await CreateRoleAsync(admin, "Writers", Permissions.Notes.Read, Permissions.Notes.Write);
        var userId = await CreateUserAsync(admin, "mover@example.test", readers);
        var client = Anonymous();
        var session = await client.LoginAsync("mover@example.test", Password);
        client.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);
        (await client.GetEnvelopeAsync("/api/notes")).Status.ShouldBe(HttpStatusCode.OK);

        var updated = await admin.PutEnvelopeAsync($"/api/users/{userId}", new { displayName = "Mover", roleId = writers });
        updated.Status.ShouldBe(HttpStatusCode.OK);

        // The old token carries the old permissions, so it stops working at once...
        (await client.GetEnvelopeAsync("/api/notes")).Status.ShouldBe(HttpStatusCode.Unauthorized);

        // ...and a refresh issues one with the new permissions.
        var refreshed = await client.PostWithCookieAsync("/api/auth/refresh", session.RefreshCookie);
        refreshed.Status.ShouldBe(HttpStatusCode.OK);
        refreshed.Data.GetProperty("user").GetProperty("permissions").EnumerateArray()
            .Select(permission => permission.GetString()).ShouldContain(Permissions.Notes.Write);
    }

    [Fact]
    public async Task A_deactivated_user_is_signed_out_everywhere_and_cannot_sign_in()
    {
        var admin = await AsAdminAsync();
        var roleId = await CreateRoleAsync(admin, "Readers", Permissions.Notes.Read);
        var userId = await CreateUserAsync(admin, "leaver@example.test", roleId);
        var client = Anonymous();
        var session = await client.LoginAsync("leaver@example.test", Password);
        client.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);

        var deactivated = await admin.PutEnvelopeAsync($"/api/users/{userId}/active", new { isActive = false });

        deactivated.Status.ShouldBe(HttpStatusCode.OK);
        deactivated.Data.GetProperty("isActive").GetBoolean().ShouldBeFalse();
        (await client.GetEnvelopeAsync("/api/notes")).Status.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.PostWithCookieAsync("/api/auth/refresh", session.RefreshCookie)).Status.ShouldBe(HttpStatusCode.Unauthorized);
        (await Anonymous().PostEnvelopeAsync("/api/auth/login", new { email = "leaver@example.test", password = Password }))
            .ErrorCode.ShouldBe("auth.invalid_credentials");

        var reactivated = await admin.PutEnvelopeAsync($"/api/users/{userId}/active", new { isActive = true });
        reactivated.Data.GetProperty("isActive").GetBoolean().ShouldBeTrue();
        (await Anonymous().PostEnvelopeAsync("/api/auth/login", new { email = "leaver@example.test", password = Password }))
            .Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Nobody_can_lock_everyone_out()
    {
        var admin = await AsAdminAsync();
        var me = (await admin.GetEnvelopeAsync("/api/auth/me")).Data.GetProperty("id").GetGuid();
        var readers = await CreateRoleAsync(admin, "Readers", Permissions.Notes.Read);

        var deactivateSelf = await admin.PutEnvelopeAsync($"/api/users/{me}/active", new { isActive = false });
        deactivateSelf.Status.ShouldBe(HttpStatusCode.Conflict);
        deactivateSelf.ErrorCode.ShouldBe("users.cannot_deactivate_self");

        var demoteLastAdmin = await admin.PutEnvelopeAsync($"/api/users/{me}", new { displayName = "Admin", roleId = readers });
        demoteLastAdmin.Status.ShouldBe(HttpStatusCode.Conflict);
        demoteLastAdmin.ErrorCode.ShouldBe("users.last_administrator");
    }

    [Fact]
    public async Task A_missing_user_is_not_found()
    {
        var admin = await AsAdminAsync();

        var response = await admin.GetEnvelopeAsync($"/api/users/{Guid.NewGuid()}");

        response.Status.ShouldBe(HttpStatusCode.NotFound);
        response.ErrorCode.ShouldBe("users.not_found");
    }
}
