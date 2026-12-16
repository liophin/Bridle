using System.Diagnostics;
using Bridle.Application.Common.Models;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bridle.Application.Common.Behaviors;

/// <summary>
/// Logs how each request ended and how long it took. A failed result is logged at information level with its code;
/// a slow request at warning level. Request bodies are never logged: they may carry passwords.
/// </summary>
public sealed partial class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private static readonly TimeSpan s_slowThreshold = TimeSpan.FromMilliseconds(500);

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);
        var name = typeof(TRequest).Name;
        var started = Stopwatch.GetTimestamp();
        var response = await next(cancellationToken);
        var elapsed = Stopwatch.GetElapsedTime(started);

        if (FailureCode(response) is { } code)
        {
            LogFailed(logger, name, code, elapsed.TotalMilliseconds);
        }
        else if (elapsed > s_slowThreshold)
        {
            LogSlow(logger, name, elapsed.TotalMilliseconds);
        }
        else
        {
            LogHandled(logger, name, elapsed.TotalMilliseconds);
        }

        return response;
    }

    private static string? FailureCode(TResponse response) => response switch
    {
        null => null,
        _ when response.GetType().IsGenericType
            && response.GetType().GetGenericTypeDefinition() == typeof(Result<>)
            => (response.GetType().GetProperty(nameof(Result<object>.Error))?.GetValue(response) as Error)?.Code,
        _ => null
    };

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Request} handled in {ElapsedMs:0} ms")]
    private static partial void LogHandled(ILogger logger, string request, double elapsedMs);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Request} failed with {ErrorCode} in {ElapsedMs:0} ms")]
    private static partial void LogFailed(ILogger logger, string request, string errorCode, double elapsedMs);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Request} was slow: {ElapsedMs:0} ms")]
    private static partial void LogSlow(ILogger logger, string request, double elapsedMs);
}
