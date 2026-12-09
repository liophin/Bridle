namespace Bridle.Application.Common.Authorization;

/// <summary>Claim names in the access token. Short on purpose: they travel with every request.</summary>
public static class BridleClaimTypes
{
    public const string Subject = "sub";
    public const string Email = "email";
    public const string Name = "name";
    public const string Role = "role";
    public const string Permission = "perm";
    public const string SecurityStamp = "stamp";
}
