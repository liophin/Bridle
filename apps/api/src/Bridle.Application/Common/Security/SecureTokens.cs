using System.Security.Cryptography;
using System.Text;

namespace Bridle.Application.Common.Security;

/// <summary>Opaque random tokens and the hash under which they are stored.</summary>
public static class SecureTokens
{
    /// <summary>256 random bits, URL-safe.</summary>
    public static string Create()
    {
        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    /// <summary>SHA-256, hex. A database leak then yields no usable token.</summary>
    public static string Hash(string token)
    {
        ArgumentException.ThrowIfNullOrEmpty(token);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
