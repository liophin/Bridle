using System.Net;
using Bridle.Application.Common.Authorization;
using Bridle.IntegrationTests.Infrastructure;

namespace Bridle.IntegrationTests.Identity;

public sealed class RolesTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Password = "a-long-enough-password";

    private static async Task<Guid> AdministratorRoleIdAsync(HttpClient admin)
    {
        var roles = await admin.GetEnvelopeAsync("/api/roles?pageSize=100");
        return roles.Data.GetProperty("items").EnumerateArray()
            .Single(role => role.GetProperty("isSystem").GetBoolean())
            .GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task The_administrator_role_is_listed_as_a_system_role_with_every_permission()
    {
        var admin = await AsAdminAsync();

        var roles = await admin.GetEnvelopeAsync("/api/roles");

        var administrator = roles.Data.GetProperty("items").EnumerateArray().Single();
        administrator.GetProperty("name").GetString().ShouldBe("Administrator");
        administrator.GetProperty("isSystem").GetBoolean().ShouldBeTrue();
        administrator.GetProperty("userCount").GetInt32().ShouldBe(1);
        administrator.GetProperty("permissions").GetArrayLength().ShouldBe(Permissions.All.Count);
    }

    [Fact]
    public async Task The_permission_catalogue_lists_every_code()
    {
        var admin = await AsAdminAsync();

        var response = await admin.GetEnvelopeAsync("/api/roles/permissions");

        response.Data.EnumerateArray().Select(code => code.GetString()).ShouldBe(Permissions.All);
    }

    [Fact]
    public async Task A_role_may_only_grant_permissions_that_exist()
    {
        var admin = await AsAdminAsync();

        var response = await admin.PostEnvelopeAsync("/api/roles", new { name = "Odd", permissions = new[] { "notes.read", "notes.fly" } });

        response.Status.ShouldBe(HttpStatusCode.BadRequest);
        response.FieldCodes("permissions").ShouldContain("validation.unknown_permission");
    }

    [Fact]
    public async Task Role_names_are_unique()
    {
        var admin = await AsAdminAsync();
        await admin.PostEnvelopeAsync("/api/roles", new { name = "Editors", permissions = Array.Empty<string>() });

        var response = await admin.PostEnvelopeAsync("/api/roles", new { name = "Editors", permissions = Array.Empty<string>() });

        response.Status.ShouldBe(HttpStatusCode.Conflict);
        response.ErrorCode.ShouldBe("roles.duplicate_name");
    }

    [Fact]
    public async Task The_administrator_role_cannot_be_changed_or_deleted()
    {
        var admin = await AsAdminAsync();
        var id = await AdministratorRoleIdAsync(admin);

        var update = await admin.PutEnvelopeAsync($"/api/roles/{id}", new { name = "Admins", permissions = Array.Empty<string>() });
        update.Status.ShouldBe(HttpStatusCode.Conflict);
        update.ErrorCode.ShouldBe("roles.system_role");

        var delete = await admin.DeleteEnvelopeAsync($"/api/roles/{id}");
        delete.Status.ShouldBe(HttpStatusCode.Conflict);
        delete.ErrorCode.ShouldBe("roles.system_role");
    }

    [Fact]
    public async Task Changing_a_roles_permissions_reaches_its_members_on_their_next_request()
    {
        var admin = await AsAdminAsync();
        var created = await admin.PostEnvelopeAsync("/api/roles", new { name = "Readers", permissions = new[] { Permissions.Notes.Read } });
        var roleId = created.Data.GetProperty("id").GetGuid();
        await admin.PostEnvelopeAsync("/api/users", new { email = "member@example.test", displayName = "Member", password = Password, roleId });
        var client = Anonymous();
        var session = await client.LoginAsync("member@example.test", Password);
        client.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);
        (await client.PostEnvelopeAsync("/api/notes", new { title = "x", content = (string?)null, isPinned = false }))
            .Status.ShouldBe(HttpStatusCode.Forbidden);

        var updated = await admin.PutEnvelopeAsync($"/api/roles/{roleId}",
            new { name = "Writers", permissions = new[] { Permissions.Notes.Read, Permissions.Notes.Write } });
        updated.Status.ShouldBe(HttpStatusCode.OK);
        updated.Data.GetProperty("userCount").GetInt32().ShouldBe(1);

        (await client.GetEnvelopeAsync("/api/notes")).Status.ShouldBe(HttpStatusCode.Unauthorized);
        var refreshed = await client.PostWithCookieAsync("/api/auth/refresh", session.RefreshCookie);
        client.DefaultRequestHeaders.Authorization = new("Bearer", refreshed.Data.GetProperty("accessToken").GetString());
        (await client.PostEnvelopeAsync("/api/notes", new { title = "x", content = (string?)null, isPinned = false }))
            .Status.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task A_role_in_use_cannot_be_deleted_and_an_unused_one_can()
    {
        var admin = await AsAdminAsync();
        var used = (await admin.PostEnvelopeAsync("/api/roles", new { name = "Used", permissions = Array.Empty<string>() }))
            .Data.GetProperty("id").GetGuid();
        var unused = (await admin.PostEnvelopeAsync("/api/roles", new { name = "Unused", permissions = Array.Empty<string>() }))
            .Data.GetProperty("id").GetGuid();
        await admin.PostEnvelopeAsync("/api/users", new { email = "holder@example.test", displayName = "Holder", password = Password, roleId = used });

        var inUse = await admin.DeleteEnvelopeAsync($"/api/roles/{used}");
        inUse.Status.ShouldBe(HttpStatusCode.Conflict);
        inUse.ErrorCode.ShouldBe("roles.in_use");

        (await admin.DeleteEnvelopeAsync($"/api/roles/{unused}")).Status.ShouldBe(HttpStatusCode.NoContent);
        (await admin.GetEnvelopeAsync("/api/roles")).Data.GetProperty("totalCount").GetInt32().ShouldBe(2);
    }
}
