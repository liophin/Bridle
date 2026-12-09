using Bridle.Api.Middleware;
using Bridle.Application.Common.Authorization;
using Bridle.Application.Common.Interfaces;

namespace Bridle.Api.Services;

/// <summary>The caller and request facts, read from the current <see cref="HttpContext"/>.</summary>
public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser, IRequestContext
{
    public Guid? UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirst(BridleClaimTypes.Subject)?.Value, out var id) ? id : null;

    public bool IsAuthenticated => accessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public string? CorrelationId => accessor.HttpContext?.Items[CorrelationIdMiddleware.ItemKey] as string;

    public bool HasPermission(string permission) =>
        accessor.HttpContext?.User.HasClaim(BridleClaimTypes.Permission, permission) == true;
}
