using Bridle.Application.Common.Behaviors;
using Bridle.Application.Common.Validation;
using FluentValidation;
using MediatR;

namespace Bridle.UnitTests.Common;

public sealed class ValidationBehaviorTests
{
    public sealed record Probe(string Name, int Count) : IRequest<string>;

    private sealed class ProbeValidator : AbstractValidator<Probe>
    {
        public ProbeValidator()
        {
            RuleFor(probe => probe.Name).NotEmpty().MaximumLength(5);
            RuleFor(probe => probe.Count).InclusiveBetween(1, 10);
        }
    }

    [Fact]
    public async Task Valid_requests_reach_the_handler()
    {
        var behavior = new ValidationBehavior<Probe, string>([new ProbeValidator()]);

        var response = await behavior.Handle(new Probe("ok", 3), () => Task.FromResult("handled"), CancellationToken.None);

        response.ShouldBe("handled");
    }

    [Fact]
    public async Task Invalid_requests_never_reach_the_handler_and_report_codes_per_camel_case_field()
    {
        var behavior = new ValidationBehavior<Probe, string>([new ProbeValidator()]);
        var reached = false;

        var exception = await Should.ThrowAsync<RequestValidationException>(() =>
            behavior.Handle(new Probe("far too long", 99), () =>
            {
                reached = true;
                return Task.FromResult("handled");
            }, CancellationToken.None));

        reached.ShouldBeFalse();
        exception.Errors["name"].Single().Code.ShouldBe(ValidationCodes.MaxLength);
        exception.Errors["name"].Single().Params!["max"].ShouldBe(5);
        exception.Errors["count"].Single().Code.ShouldBe(ValidationCodes.Range);
    }

    [Fact]
    public async Task Requests_without_validators_pass_through()
    {
        var behavior = new ValidationBehavior<Probe, string>([]);

        var response = await behavior.Handle(new Probe(string.Empty, 0), () => Task.FromResult("handled"), CancellationToken.None);

        response.ShouldBe("handled");
    }
}
