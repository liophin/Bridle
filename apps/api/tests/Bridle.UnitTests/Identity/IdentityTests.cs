using Bridle.Application.Common.Authorization;
using Bridle.Application.Common.Security;
using Bridle.Domain.Common;
using Bridle.Domain.Identity;
using Bridle.Infrastructure.Authentication;

namespace Bridle.UnitTests.Identity;

public sealed class IdentityTests
{
    private static readonly DateTimeOffset s_now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Emails_are_stored_in_one_canonical_form() =>
        User.Create("  Someone@Example.TEST ", "Someone", "hash", Guid.NewGuid()).Email.ShouldBe("someone@example.test");

    [Fact]
    public void A_user_needs_a_display_name() =>
        Should.Throw<DomainException>(() => User.Create("a@example.test", " ", "hash", Guid.NewGuid()));

    [Fact]
    public void Changing_the_password_invalidates_issued_sessions()
    {
        var user = User.Create("a@example.test", "A", "old-hash", Guid.NewGuid());
        var stamp = user.SecurityStamp;

        user.ChangePassword("new-hash");

        user.SecurityStamp.ShouldNotBe(stamp);
    }

    [Fact]
    public void Upgrading_the_hash_keeps_sessions_valid()
    {
        var user = User.Create("a@example.test", "A", "old-hash", Guid.NewGuid());
        var stamp = user.SecurityStamp;

        user.UpgradePasswordHash("stronger-hash");

        user.SecurityStamp.ShouldBe(stamp);
    }

    [Fact]
    public void Role_permissions_are_distinct_and_sorted()
    {
        var role = Role.Create("Editor", ["notes.write", "notes.read", "notes.read", " "]);

        role.Permissions.ShouldBe(["notes.read", "notes.write"]);
    }

    [Fact]
    public void A_refresh_token_is_active_until_it_expires_or_is_revoked()
    {
        var token = RefreshToken.Issue(Guid.NewGuid(), Guid.NewGuid(), "hash", s_now, TimeSpan.FromDays(1));

        token.IsActive(s_now.AddHours(23)).ShouldBeTrue();
        token.IsActive(s_now.AddDays(2)).ShouldBeFalse();

        token.Revoke(s_now, "rotated", Guid.NewGuid());

        token.IsActive(s_now).ShouldBeFalse();
        token.WasRotated.ShouldBeTrue();
    }

    [Fact]
    public void Revoking_twice_keeps_the_first_reason()
    {
        var token = RefreshToken.Issue(Guid.NewGuid(), Guid.NewGuid(), "hash", s_now, TimeSpan.FromDays(1));

        token.Revoke(s_now, "signed_out");
        token.Revoke(s_now.AddMinutes(1), "reuse_detected");

        token.RevocationReason.ShouldBe("signed_out");
    }

    [Fact]
    public void Tokens_are_random_and_stored_only_as_a_hash()
    {
        var first = SecureTokens.Create();
        var second = SecureTokens.Create();

        first.ShouldNotBe(second);
        SecureTokens.Hash(first).ShouldNotBe(first);
        SecureTokens.Hash(first).ShouldBe(SecureTokens.Hash(first));
        SecureTokens.Hash(first).Length.ShouldBe(64);
    }

    [Fact]
    public void Passwords_verify_against_their_own_hash_only()
    {
        var hasher = new PasswordHasher();
        var hash = hasher.Hash("correct horse battery staple");

        hasher.Verify(hash, "correct horse battery staple", out var needsRehash).ShouldBeTrue();
        needsRehash.ShouldBeFalse();
        hasher.Verify(hash, "wrong", out _).ShouldBeFalse();
    }

    [Fact]
    public void Every_permission_is_an_area_dot_action_code_and_unique()
    {
        Permissions.All.ShouldNotBeEmpty();
        Permissions.All.ShouldBeUnique();
        Permissions.All.ShouldAllBe(permission => System.Text.RegularExpressions.Regex.IsMatch(permission, "^[a-z]+(\\.[a-z_]+)+$"));
    }
}
