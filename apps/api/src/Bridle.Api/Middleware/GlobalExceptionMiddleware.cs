using Bridle.Api.Contracts;
using Bridle.Application.Common.Validation;
using Bridle.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Bridle.Api.Middleware;

/// <summary>
/// Turns an exception into the envelope. Validation is 400 with field details, a domain rule 400, a lost race on a
/// unique key or a concurrent update 409, anything else a logged, generic 500. Under the Testing environment the
/// unexpected exception is rethrown so a test sees the real failure.
/// </summary>
public sealed partial class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger,
    IHostEnvironment environment)
{
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        try
        {
            await next(context);
        }
        catch (RequestValidationException exception)
        {
            await WriteAsync(context, StatusCodes.Status400BadRequest, ValidationCodes.Failed, exception.Message, exception.Errors);
        }
        catch (DomainException exception)
        {
            await WriteAsync(context, StatusCodes.Status400BadRequest, "domain.rule_violation", exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            await WriteAsync(context, StatusCodes.Status409Conflict, "conflict.concurrent_update",
                "The record was changed by someone else. Refresh and try again.");
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two requests passed the handler's duplicate check at once; the database index caught the second.
            await WriteAsync(context, StatusCodes.Status409Conflict, "conflict.duplicate", "The record already exists.");
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client went away; there is nobody to answer.
        }
        catch (Exception exception) when (!environment.IsEnvironment("Testing"))
        {
            LogUnhandled(logger, exception);
            await WriteAsync(context, StatusCodes.Status500InternalServerError, "server.error", "An unexpected error occurred.");
        }
    }

    private static async Task WriteAsync(HttpContext context, int status, string code, string message, object? details = null)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(ApiResponse.Fail(code, message, details));
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception while processing the request")]
    private static partial void LogUnhandled(ILogger logger, Exception exception);
}
