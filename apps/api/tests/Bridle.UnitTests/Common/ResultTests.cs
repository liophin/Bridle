using Bridle.Application.Common.Models;

namespace Bridle.UnitTests.Common;

public sealed class ResultTests
{
    private static readonly Error s_notFound = Error.NotFound("things.not_found", "No such thing.");

    [Fact]
    public void A_value_converts_to_a_success()
    {
        Result<int> result = 42;

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
        result.Error.ShouldBeNull();
    }

    [Fact]
    public void An_error_converts_to_a_failure()
    {
        Result<int> result = s_notFound;

        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldBe(s_notFound);
    }

    [Fact]
    public void Details_are_attached_without_changing_the_code()
    {
        var detailed = s_notFound.WithDetails(new { id = 7 });

        detailed.Code.ShouldBe("things.not_found");
        detailed.Details.ShouldNotBeNull();
    }
}
