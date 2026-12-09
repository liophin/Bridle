using System.Security.Claims;
using Bridle.Api.Authorization;
using Bridle.Application.Common.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace Bridle.UnitTests.Identity;

public sealed class PermissionAuthorizationHandlerTests
{
    private static async Task<bool> AuthorizeAsync(string required, params string[] held)
    {
        var requirement = new PermissionRequirement(required);
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            held.Select(permission => new Claim(BridleClaimTypes.Permission, permission)), "test"));
        var context = new AuthorizationHandlerContext([requirement], user, null);

        await new PermissionAuthorizationHandler().HandleAsync(context);
        return context.HasSucceeded;
    }

    [Fact]
    public async Task A_held_permission_succeeds() =>
        (await AuthorizeAsync(Permissions.Notes.Read, Permissions.Notes.Read)).ShouldBeTrue();

    [Fact]
    public async Task A_missing_permission_fails() =>
        (await AuthorizeAsync(Permissions.Notes.Delete, Permissions.Notes.Read)).ShouldBeFalse();

    [Fact]
    public async Task Permissions_match_exactly_not_by_prefix() =>
        (await AuthorizeAsync("notes.read", "notes.read.all", "notes")).ShouldBeFalse();
}
