using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Bridle.IntegrationTests.Infrastructure;

/// <summary>A response with its envelope already parsed.</summary>
public sealed record Envelope(HttpStatusCode Status, JsonElement Root, HttpResponseMessage Response)
{
    public bool Success => Root.GetProperty("success").GetBoolean();

    public JsonElement Data => Root.GetProperty("data");

    public string? ErrorCode => Root.GetProperty("error") is { ValueKind: JsonValueKind.Object } error
        ? error.GetProperty("code").GetString()
        : null;

    /// <summary>The codes a <c>validation.failed</c> response reports on one field.</summary>
    public string[] FieldCodes(string field) =>
        Root.GetProperty("error").GetProperty("details").TryGetProperty(field, out var errors)
            ? errors.EnumerateArray().Select(error => error.GetProperty("code").GetString()!).ToArray()
            : [];

    public T DataAs<T>() => Data.Deserialize<T>(HttpExtensions.Json)!;

    public string? SetCookie(string name) =>
        Response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.FirstOrDefault(value => value.StartsWith(name + "=", StringComparison.Ordinal))
            : null;
}

public sealed record SessionData(string AccessToken, string RefreshCookie);

public static class HttpExtensions
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task<Envelope> ReadEnvelopeAsync(this HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var root = string.IsNullOrEmpty(body) ? default : JsonDocument.Parse(body).RootElement;
        return new Envelope(response.StatusCode, root, response);
    }

    public static async Task<Envelope> GetEnvelopeAsync(this HttpClient client, string url)
    {
        ArgumentNullException.ThrowIfNull(client);
        return await (await client.GetAsync(new Uri(url, UriKind.Relative), TestContext.Current.CancellationToken)).ReadEnvelopeAsync();
    }

    public static async Task<Envelope> PostEnvelopeAsync<T>(this HttpClient client, string url, T body)
    {
        ArgumentNullException.ThrowIfNull(client);
        return await (await client.PostAsJsonAsync(new Uri(url, UriKind.Relative), body, Json, TestContext.Current.CancellationToken)).ReadEnvelopeAsync();
    }

    public static async Task<Envelope> PutEnvelopeAsync<T>(this HttpClient client, string url, T body)
    {
        ArgumentNullException.ThrowIfNull(client);
        return await (await client.PutAsJsonAsync(new Uri(url, UriKind.Relative), body, Json, TestContext.Current.CancellationToken)).ReadEnvelopeAsync();
    }

    public static async Task<Envelope> DeleteEnvelopeAsync(this HttpClient client, string url)
    {
        ArgumentNullException.ThrowIfNull(client);
        return await (await client.DeleteAsync(new Uri(url, UriKind.Relative), TestContext.Current.CancellationToken)).ReadEnvelopeAsync();
    }

    /// <summary>Signs in and returns the access token and the refresh cookie as <c>name=value</c>.</summary>
    public static async Task<SessionData> LoginAsync(this HttpClient client, string email, string password)
    {
        var login = await client.PostEnvelopeAsync("/api/auth/login", new { email, password });
        login.Status.ShouldBe(HttpStatusCode.OK);
        var cookie = login.SetCookie("bridle_rt")!.Split(';')[0];
        return new SessionData(login.Data.GetProperty("accessToken").GetString()!, cookie);
    }

    /// <summary>POSTs to an auth endpoint with the refresh cookie attached by hand, as the browser would.</summary>
    public static async Task<Envelope> PostWithCookieAsync(this HttpClient client, string url, string cookie)
    {
        ArgumentNullException.ThrowIfNull(client);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(url, UriKind.Relative));
        request.Headers.Add("Cookie", cookie);
        return await (await client.SendAsync(request, TestContext.Current.CancellationToken)).ReadEnvelopeAsync();
    }
}
