using Bridle.Domain.Common;

namespace Bridle.Domain.Identity;

/// <summary>
/// One link in a rotating chain of refresh tokens. Only a hash of the token is stored. Every use replaces the token
/// with a new one in the same <see cref="FamilyId"/>; presenting a token that was already replaced means it was
/// copied, and the whole family is revoked.
/// </summary>
public sealed class RefreshToken : Entity
{
    private RefreshToken()
    {
    }

    public Guid UserId { get; private set; }
    public Guid FamilyId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public Guid? ReplacedById { get; private set; }
    public string? RevocationReason { get; private set; }

    public static RefreshToken Issue(Guid userId, Guid familyId, string tokenHash, DateTimeOffset now, TimeSpan lifetime) => new()
    {
        UserId = userId,
        FamilyId = familyId,
        TokenHash = tokenHash,
        CreatedAt = now,
        ExpiresAt = now.Add(lifetime)
    };

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && now < ExpiresAt;

    public bool WasRotated => ReplacedById is not null;

    public void Revoke(DateTimeOffset now, string reason, Guid? replacedById = null)
    {
        if (RevokedAt is not null)
        {
            return;
        }

        RevokedAt = now;
        RevocationReason = reason;
        ReplacedById = replacedById;
    }
}
