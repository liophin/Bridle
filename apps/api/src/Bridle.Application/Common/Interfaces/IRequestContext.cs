namespace Bridle.Application.Common.Interfaces;

/// <summary>Facts about the current request that are not about the user.</summary>
public interface IRequestContext
{
    /// <summary>The id echoed in the <c>X-Correlation-Id</c> header and attached to logs and audit entries.</summary>
    string? CorrelationId { get; }
}
