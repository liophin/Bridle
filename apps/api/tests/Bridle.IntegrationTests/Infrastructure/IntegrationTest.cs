namespace Bridle.IntegrationTests.Infrastructure;

/// <summary>
/// The base of every integration test class. The database is reset before each test, so tests never depend on one
/// another; a test that needs data creates it through the API, as a client would.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public abstract class IntegrationTest(ApiFactory factory) : IAsyncLifetime
{
    protected ApiFactory Factory { get; } = factory;

    public async ValueTask InitializeAsync()
    {
        Assert.SkipWhen(Factory.UnavailableReason is not null, Factory.UnavailableReason ?? string.Empty);
        await Factory.ResetDatabaseAsync();
    }

    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    /// <summary>A client with no cookies and no token.</summary>
    protected HttpClient Anonymous() => Factory.CreateClient(new() { HandleCookies = false });

    /// <summary>A client signed in as the seeded administrator.</summary>
    protected async Task<HttpClient> AsAdminAsync()
    {
        var client = Anonymous();
        var session = await client.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);
        client.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);
        return client;
    }
}
