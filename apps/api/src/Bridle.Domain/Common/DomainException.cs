namespace Bridle.Domain.Common;

/// <summary>
/// Thrown when an operation would break an invariant the entity guards. The API answers it with
/// 400 <c>domain.rule_violation</c>; a handler that can foresee the case returns a typed error instead.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }

    public DomainException()
    {
    }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
