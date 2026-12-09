namespace Bridle.Application.Common.Interfaces;

public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>True when the password matches. <paramref name="needsRehash"/> is set when the hash uses outdated parameters.</summary>
    bool Verify(string hash, string password, out bool needsRehash);
}
