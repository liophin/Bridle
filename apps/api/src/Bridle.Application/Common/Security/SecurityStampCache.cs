namespace Bridle.Application.Common.Security;

/// <summary>
/// The cache key under which a user's security stamp is kept while access tokens are validated. A command that
/// rotates the stamp removes this key, so the change takes effect on the next request rather than within a minute.
/// </summary>
public static class SecurityStampCache
{
    public static string Key(Guid userId) => $"auth:stamp:{userId:N}";
}
