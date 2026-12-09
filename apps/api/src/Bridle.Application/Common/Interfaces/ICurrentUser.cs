namespace Bridle.Application.Common.Interfaces;

/// <summary>
/// The caller, read from the validated access token. Handlers take the acting user from here and never from a
/// route, query string or body.
/// </summary>
public interface ICurrentUser
{
    Guid? UserId { get; }

    bool IsAuthenticated { get; }

    bool HasPermission(string permission);
}
