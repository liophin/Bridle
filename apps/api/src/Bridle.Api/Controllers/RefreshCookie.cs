namespace Bridle.Api.Controllers;

/// <summary>
/// The refresh token travels only in this HttpOnly cookie, scoped to the auth path so the browser attaches it to
/// nothing else. <c>Secure</c> and <c>SameSite=Strict</c> always; browsers accept a Secure cookie on
/// <c>http://localhost</c>.
/// </summary>
public static class RefreshCookie
{
    public const string Name = "bridle_rt";
    public const string Path = "/api/auth";

    public static void Write(HttpResponse response, string token, DateTimeOffset expiresAt)
    {
        ArgumentNullException.ThrowIfNull(response);
        response.Cookies.Append(Name, token, Options(expiresAt));
    }

    public static string? Read(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return request.Cookies.TryGetValue(Name, out var token) ? token : null;
    }

    public static void Clear(HttpResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        response.Cookies.Delete(Name, Options(null));
    }

    private static CookieOptions Options(DateTimeOffset? expiresAt) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expiresAt,
        IsEssential = true
    };
}
