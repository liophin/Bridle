using System.Net;
using Bridle.Application.Common.Authorization;
using Bridle.IntegrationTests.Infrastructure;

namespace Bridle.IntegrationTests.Identity;

/// <summary>
/// A manager who may manage users and roles, but is not an administrator, must not be able to reach anything above
/// their own permissions, directly or through someone else.
/// </summary>
public sealed class PrivilegeEscalationTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Password = "a-long-enough-password";

    private static readonly string[] s_managerPermissions =
    [
        Permissions.Users.Read,
        Permissions.Users.Write,
        Permissions.Roles.Read,
        Permissions.Roles.Write,
        Permissions.Notes.Read,
    ];

    private sealed record Setup(HttpClient Admin, HttpClient Manager, Guid ManagerId, Guid ManagerRoleId, Guid AdministratorRoleId, Guid AdminId);

    private async Task<Setup> ArrangeAsync()
    {
        var admin = await AsAdminAsync();
        var roles = await admin.GetEnvelopeAsync("/api/roles?pageSize=100");
        var administratorRoleId = roles.Data.GetProperty("items").EnumerateArray()
            .Single(role => role.GetProperty("isSystem").GetBoolean()).GetProperty("id").GetGuid();
        var adminId = (await admin.GetEnvelopeAsync("/api/auth/me")).Data.GetProperty("id").GetGuid();

        var managerRoleId = (await admin.PostEnvelopeAsync("/api/roles", new { name = "Managers", permissions = s_managerPermissions }))
            .Data.GetProperty("id").GetGuid();
        var managerId = (await admin.PostEnvelopeAsync("/api/users",
                new { email = "manager@example.test", displayName = "Manager", password = Password, roleId = managerRoleId }))
            .Data.GetProperty("id").GetGuid();

        var manager = Anonymous();
        var session = await manager.LoginAsync("manager@example.test", Password);
        manager.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);
        return new Setup(admin, manager, managerId, managerRoleId, administratorRoleId, adminId);
    }

    [Fact]
    public async Task A_manager_cannot_make_themselves_an_administrator()
    {
        var setup = await ArrangeAsync();

        var response = await setup.Manager.PutEnvelopeAsync($"/api/users/{setup.ManagerId}",
            new { displayName = "Manager", roleId = setup.AdministratorRoleId });

        response.Status.ShouldBe(HttpStatusCode.Forbidden);
        response.ErrorCode.ShouldBe("users.role_exceeds_caller");
    }

    [Fact]
    public async Task A_manager_cannot_create_an_administrator()
    {
        var setup = await ArrangeAsync();

        var response = await setup.Manager.PostEnvelopeAsync("/api/users",
            new { email = "sneaky@example.test", displayName = "Sneaky", password = Password, roleId = setup.AdministratorRoleId });

        response.Status.ShouldBe(HttpStatusCode.Forbidden);
        response.ErrorCode.ShouldBe("users.role_exceeds_caller");
    }

    [Fact]
    public async Task A_manager_cannot_deactivate_or_demote_someone_above_them()
    {
        var setup = await ArrangeAsync();

        var deactivate = await setup.Manager.PutEnvelopeAsync($"/api/users/{setup.AdminId}/active", new { isActive = false });
        deactivate.Status.ShouldBe(HttpStatusCode.Forbidden);
        deactivate.ErrorCode.ShouldBe("users.outranks_caller");

        var demote = await setup.Manager.PutEnvelopeAsync($"/api/users/{setup.AdminId}",
            new { displayName = "Admin", roleId = setup.ManagerRoleId });
        demote.Status.ShouldBe(HttpStatusCode.Forbidden);
        demote.ErrorCode.ShouldBe("users.outranks_caller");
    }

    [Fact]
    public async Task A_manager_cannot_add_a_permission_they_lack_to_their_own_role()
    {
        var setup = await ArrangeAsync();

        var response = await setup.Manager.PutEnvelopeAsync($"/api/roles/{setup.ManagerRoleId}",
            new { name = "Managers", permissions = s_managerPermissions.Append(Permissions.Notes.Delete).ToArray() });

        response.Status.ShouldBe(HttpStatusCode.Forbidden);
        response.ErrorCode.ShouldBe("roles.exceeds_caller");
    }

    [Fact]
    public async Task A_manager_cannot_create_a_role_with_permissions_they_lack()
    {
        var setup = await ArrangeAsync();

        var response = await setup.Manager.PostEnvelopeAsync("/api/roles", new { name = "Deleters", permissions = new[] { Permissions.Notes.Delete } });

        response.Status.ShouldBe(HttpStatusCode.Forbidden);
        response.ErrorCode.ShouldBe("roles.exceeds_caller");
    }

    [Fact]
    public async Task A_manager_cannot_edit_or_delete_a_role_above_them()
    {
        var setup = await ArrangeAsync();
        var editorsId = (await setup.Admin.PostEnvelopeAsync("/api/roles",
                new { name = "Editors", permissions = new[] { Permissions.Notes.Read, Permissions.Notes.Write } }))
            .Data.GetProperty("id").GetGuid();

        var strip = await setup.Manager.PutEnvelopeAsync($"/api/roles/{editorsId}", new { name = "Editors", permissions = Array.Empty<string>() });
        strip.Status.ShouldBe(HttpStatusCode.Forbidden);
        strip.ErrorCode.ShouldBe("roles.exceeds_caller");

        var delete = await setup.Manager.DeleteEnvelopeAsync($"/api/roles/{editorsId}");
        delete.Status.ShouldBe(HttpStatusCode.Forbidden);
        delete.ErrorCode.ShouldBe("roles.exceeds_caller");
    }

    [Fact]
    public async Task A_manager_can_still_manage_everything_within_their_own_permissions()
    {
        var setup = await ArrangeAsync();

        var readersId = (await setup.Manager.PostEnvelopeAsync("/api/roles", new { name = "Readers", permissions = new[] { Permissions.Notes.Read } }))
            .Data.GetProperty("id").GetGuid();
        var created = await setup.Manager.PostEnvelopeAsync("/api/users",
            new { email = "reader@example.test", displayName = "Reader", password = Password, roleId = readersId });
        created.Status.ShouldBe(HttpStatusCode.Created);
        var readerId = created.Data.GetProperty("id").GetGuid();

        (await setup.Manager.PutEnvelopeAsync($"/api/users/{readerId}/active", new { isActive = false })).Status.ShouldBe(HttpStatusCode.OK);
        (await setup.Manager.PutEnvelopeAsync($"/api/roles/{readersId}",
            new { name = "Readers", permissions = new[] { Permissions.Notes.Read, Permissions.Users.Read } })).Status.ShouldBe(HttpStatusCode.OK);
    }
}
