using Bridle.Application.Common.Authorization;
using Bridle.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace Bridle.Api.Authorization;

/// <summary>
/// Rejects an otherwise valid access token whose security stamp no longer matches the user: the password changed or
/// the account was disabled after it was issued. The stamp is cached briefly, so this costs a database read at most
/// once a minute per user.
/// </summary>
public static class SecurityStampValidator
{
    public static string CacheKey(Guid userId) => $"auth:stamp:{userId:N}";

    public static async Task ValidateAsync(TokenValidatedContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var subject = context.Principal?.FindFirst(BridleClaimTypes.Subject)?.Value;
        var stamp = context.Principal?.FindFirst(BridleClaimTypes.SecurityStamp)?.Value;
        if (!Guid.TryParse(subject, out var userId) || string.IsNullOrEmpty(stamp))
        {
            context.Fail("The token has no subject or security stamp.");
            return;
        }

        var services = context.HttpContext.RequestServices;
        var cache = services.GetRequiredService<HybridCache>();
        var current = await cache.GetOrCreateAsync(
            CacheKey(userId),
            async cancellationToken =>
            {
                var dbContext = services.GetRequiredService<AppDbContext>();
                return await dbContext.Users
                    .AsNoTracking()
                    .Where(user => user.Id == userId && user.IsActive)
                    .Select(user => user.SecurityStamp)
                    .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
            },
            new HybridCacheEntryOptions { Expiration = TimeSpan.FromMinutes(1), LocalCacheExpiration = TimeSpan.FromMinutes(1) },
            cancellationToken: context.HttpContext.RequestAborted);

        if (!string.Equals(current, stamp, StringComparison.Ordinal))
        {
            context.Fail("The session is no longer valid.");
        }
    }
}
