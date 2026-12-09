using System.ComponentModel.DataAnnotations;

namespace Bridle.Infrastructure.Authentication;

/// <summary>Bound from the <c>Jwt</c> section. Validated at startup: the API refuses to run with a weak key.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; set; } = "bridle";

    [Required]
    public string Audience { get; set; } = "bridle-admin";

    /// <summary>HMAC-SHA256 key, at least 32 characters. Supplied through the environment, never committed.</summary>
    [Required]
    [MinLength(32, ErrorMessage = "Jwt:SigningKey must be at least 32 characters.")]
    public string SigningKey { get; set; } = string.Empty;

    [Range(1, 60)]
    public int AccessTokenMinutes { get; set; } = 10;
}
