using Bridle.Api.Contracts;
using Bridle.Application.Common.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Bridle.Api.Controllers;

/// <summary>
/// The base of every API controller. Controllers are transport only: bind the request, send one command or query,
/// and turn its <see cref="Result{T}"/> into the envelope. No business logic and no data access here.
/// </summary>
[ApiController]
[Produces("application/json")]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status429TooManyRequests)]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status500InternalServerError)]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>200 with the value, or the error's status with its envelope.</summary>
    protected ActionResult<ApiResponse<T>> Respond<T>(Result<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? Ok(ApiResponse<T>.Ok(result.Value!)) : Failure(result.Error);
    }

    /// <summary>201 with the value, or the error's status with its envelope.</summary>
    protected ActionResult<ApiResponse<T>> RespondCreated<T>(Result<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, ApiResponse<T>.Ok(result.Value!)) : Failure(result.Error);
    }

    /// <summary>204 for a command with nothing to return, or the error's status with its envelope.</summary>
    protected ActionResult RespondNoContent(Result<Unit> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? NoContent() : Failure(result.Error);
    }

    protected ObjectResult Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return StatusCode(StatusCodeFor(error.Type), ApiResponse.Fail(error.Code, error.Message, error.Details));
    }

    public static int StatusCodeFor(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Failure => StatusCodes.Status500InternalServerError,
        _ => StatusCodes.Status500InternalServerError
    };
}
