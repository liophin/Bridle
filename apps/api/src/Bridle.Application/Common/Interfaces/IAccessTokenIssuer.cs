using Bridle.Domain.Identity;

namespace Bridle.Application.Common.Interfaces;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

/// <summary>Signs short-lived access tokens. The format (JWT) and the key live in Infrastructure.</summary>
public interface IAccessTokenIssuer
{
    AccessToken Issue(User user, IReadOnlyCollection<string> permissions);
}
