namespace Bridle.Application.Common.Models;

/// <summary>The kind of failure, which decides the HTTP status. The code inside <see cref="Error"/> decides the meaning.</summary>
public enum ErrorType
{
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Forbidden = 4,
    Unauthorized = 5,
    Failure = 6
}
