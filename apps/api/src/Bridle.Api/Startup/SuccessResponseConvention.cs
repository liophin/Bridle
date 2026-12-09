using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace Bridle.Api.Startup;

/// <summary>
/// Declares the 200 response of every action that returns <c>ActionResult&lt;T&gt;</c> and declares no success status
/// itself. ApiExplorer stops inferring it once any response type is declared (the error responses on
/// <c>ApiControllerBase</c>), and without it the generated client would not know the success type.
/// </summary>
public sealed class SuccessResponseConvention : IActionModelConvention
{
    public void Apply(ActionModel action)
    {
        ArgumentNullException.ThrowIfNull(action);
        var declaresSuccess = action.Filters.OfType<ProducesResponseTypeAttribute>()
            .Any(attribute => attribute.StatusCode is >= 200 and < 300);
        if (declaresSuccess || SuccessType(action.ActionMethod.ReturnType) is not { } type)
        {
            return;
        }

        action.Filters.Add(new ProducesResponseTypeAttribute(type, StatusCodes.Status200OK));
    }

    private static Type? SuccessType(Type returnType)
    {
        var type = returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>)
            ? returnType.GetGenericArguments()[0]
            : returnType;
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ActionResult<>)
            ? type.GetGenericArguments()[0]
            : null;
    }
}
