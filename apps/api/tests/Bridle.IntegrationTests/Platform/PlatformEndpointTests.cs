using System.Net;
using Bridle.IntegrationTests.Infrastructure;

namespace Bridle.IntegrationTests.Platform;

public sealed class PlatformEndpointTests(ApiFactory factory) : IntegrationTest(factory)
{
    [Fact]
    public async Task Liveness_answers_without_checking_dependencies()
    {
        var response = await Anonymous().GetAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Readiness_reports_the_database_check()
    {
        var response = await Anonymous().GetEnvelopeAsync("/health/ready");

        response.Status.ShouldBe(HttpStatusCode.OK);
        response.Root.GetProperty("status").GetString().ShouldBe("Healthy");
        response.Root.GetProperty("checks").EnumerateArray()
            .Select(check => check.GetProperty("name").GetString())
            .ShouldContain("database");
    }

    [Fact]
    public async Task Version_names_the_build()
    {
        var response = await Anonymous().GetEnvelopeAsync("/version");

        response.Status.ShouldBe(HttpStatusCode.OK);
        response.Root.GetProperty("version").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task An_unknown_route_answers_with_the_envelope()
    {
        var response = await Anonymous().GetEnvelopeAsync("/api/does-not-exist");

        response.Status.ShouldBe(HttpStatusCode.NotFound);
        response.ErrorCode.ShouldBe("route.not_found");
    }

    [Fact]
    public async Task Every_response_carries_a_correlation_id_and_security_headers()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/health", UriKind.Relative));
        request.Headers.Add("X-Correlation-Id", "test-correlation-1");

        var response = await Anonymous().SendAsync(request, TestContext.Current.CancellationToken);

        response.Headers.GetValues("X-Correlation-Id").Single().ShouldBe("test-correlation-1");
        response.Headers.GetValues("X-Content-Type-Options").Single().ShouldBe("nosniff");
    }

    [Fact]
    public async Task A_malformed_correlation_id_is_replaced()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/health", UriKind.Relative));
        request.Headers.Add("X-Correlation-Id", "<script>");

        var response = await Anonymous().SendAsync(request, TestContext.Current.CancellationToken);

        response.Headers.GetValues("X-Correlation-Id").Single().ShouldNotBe("<script>");
    }
}
