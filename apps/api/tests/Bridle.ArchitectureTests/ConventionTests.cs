using System.Reflection;
using Bridle.Api.Authorization;
using Bridle.Api.Controllers;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using NetArchTest.Rules;

namespace Bridle.ArchitectureTests;

/// <summary>
/// The conventions every feature slice follows (see docs/guide/adding-a-feature.md). They keep the codebase
/// predictable, which is what lets an agent copy the reference module correctly.
/// </summary>
public sealed class ConventionTests
{
    [Fact]
    public void Handlers_are_sealed_and_named_after_what_they_handle() =>
        LayerTests.Check(Types.InAssembly(LayerTests.Application)
            .That().ImplementInterface(typeof(IRequestHandler<,>))
            .Should().BeSealed()
            .And().HaveNameEndingWith("Handler"));

    [Fact]
    public void Validators_are_sealed_and_named_after_their_request() =>
        LayerTests.Check(Types.InAssembly(LayerTests.Application)
            .That().Inherit(typeof(AbstractValidator<>))
            .Should().BeSealed()
            .And().HaveNameEndingWith("Validator"));

    [Fact]
    public void Requests_are_commands_or_queries()
    {
        var requests = LayerTests.Application.GetTypes()
            .Where(type => type.GetInterfaces().Any(candidate =>
                candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IRequest<>)))
            .ToList();

        requests.ShouldNotBeEmpty();
        requests.ShouldAllBe(type => type.Name.EndsWith("Command", StringComparison.Ordinal)
                                     || type.Name.EndsWith("Query", StringComparison.Ordinal));
    }

    [Fact]
    public void Every_validator_belongs_to_a_request_in_its_own_folder()
    {
        var validators = LayerTests.Application.GetTypes()
            .Where(type => type.BaseType is { IsGenericType: true } baseType
                           && baseType.GetGenericTypeDefinition() == typeof(AbstractValidator<>))
            .ToList();

        foreach (var validator in validators)
        {
            var request = validator.BaseType!.GetGenericArguments()[0];
            validator.Namespace.ShouldBe(request.Namespace, $"{validator.Name} should sit beside {request.Name}");
            validator.Name.ShouldBe(request.Name + "Validator");
        }
    }

    [Fact]
    public void Controllers_derive_from_the_api_base_and_are_sealed() =>
        LayerTests.Check(Types.InAssembly(LayerTests.Api)
            .That().Inherit(typeof(ControllerBase)).And().AreNotAbstract()
            .Should().Inherit(typeof(ApiControllerBase))
            .And().BeSealed()
            .And().HaveNameEndingWith("Controller"));

    /// <summary>
    /// Every action states who may call it: a permission, plain authentication, or an explicit
    /// <c>[AllowAnonymous]</c>. Nothing is public by omission.
    /// </summary>
    [Fact]
    public void Every_endpoint_declares_its_access()
    {
        var actions = LayerTests.Api.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(ApiControllerBase)) && !type.IsAbstract)
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Select(method => (Controller: type, Method: method)))
            .Where(action => action.Method.GetCustomAttributes<HttpMethodAttribute>().Any())
            .ToList();

        actions.ShouldNotBeEmpty();
        foreach (var (controller, method) in actions)
        {
            var declared = method.GetCustomAttributes<AuthorizeAttribute>().Any()
                           || method.GetCustomAttributes<AllowAnonymousAttribute>().Any()
                           || controller.GetCustomAttributes<AuthorizeAttribute>().Any();
            declared.ShouldBeTrue($"{controller.Name}.{method.Name} declares no [HasPermission], [Authorize] or [AllowAnonymous]");
        }
    }

    [Fact]
    public void Permission_attributes_name_a_declared_permission()
    {
        var used = LayerTests.Api.GetTypes()
            .SelectMany(type => type.GetMethods().Cast<MemberInfo>().Append(type))
            .SelectMany(member => member.GetCustomAttributes<HasPermissionAttribute>())
            .Select(attribute => attribute.Permission)
            .Distinct();

        foreach (var permission in used)
        {
            Bridle.Application.Common.Authorization.Permissions.All.ShouldContain(permission);
        }
    }
}
