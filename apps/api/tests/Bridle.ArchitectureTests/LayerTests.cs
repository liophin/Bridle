using System.Reflection;
using NetArchTest.Rules;

namespace Bridle.ArchitectureTests;

/// <summary>
/// The dependency rule: Domain ← Application ← Infrastructure ← Api. Each layer may only look inward. A failure
/// here means code was put in the wrong project, not that the test needs relaxing.
/// </summary>
public sealed class LayerTests
{
    internal static readonly Assembly Domain = typeof(Bridle.Domain.Common.Entity).Assembly;
    internal static readonly Assembly Application = typeof(Bridle.Application.DependencyInjection).Assembly;
    internal static readonly Assembly Infrastructure = typeof(Bridle.Infrastructure.DependencyInjection).Assembly;
    internal static readonly Assembly Api = typeof(Program).Assembly;

    [Fact]
    public void Domain_depends_on_nothing_else() =>
        Check(Types.InAssembly(Domain).ShouldNot().HaveDependencyOnAny(
            "Bridle.Application",
            "Bridle.Infrastructure",
            "Bridle.Api",
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore",
            "MediatR",
            "FluentValidation"));

    [Fact]
    public void Application_does_not_know_about_infrastructure_or_http() =>
        Check(Types.InAssembly(Application).ShouldNot().HaveDependencyOnAny(
            "Bridle.Infrastructure",
            "Bridle.Api",
            "Npgsql",
            "Microsoft.AspNetCore",
            "StackExchange.Redis"));

    [Fact]
    public void Infrastructure_does_not_know_about_http() =>
        Check(Types.InAssembly(Infrastructure).ShouldNot().HaveDependencyOnAny("Bridle.Api", "Microsoft.AspNetCore.Mvc"));

    [Fact]
    public void Controllers_never_touch_persistence_directly() =>
        Check(Types.InAssembly(Api)
            .That().ResideInNamespace("Bridle.Api.Controllers")
            .ShouldNot().HaveDependencyOnAny("Bridle.Infrastructure", "Microsoft.EntityFrameworkCore"));

    internal static void Check(ConditionList conditions)
    {
        var result = conditions.GetResult();
        result.IsSuccessful.ShouldBeTrue(
            "Offending types: " + string.Join(", ", result.FailingTypeNames ?? []));
    }
}
