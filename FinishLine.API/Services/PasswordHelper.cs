using Microsoft.AspNetCore.Identity;

namespace FinishLine.API.Services;

/// <summary>
/// Hashes and verifies passwords using ASP.NET Core Identity's PasswordHasher
/// (PBKDF2 with a random salt). Plain-text passwords are never stored.
/// </summary>
public static class PasswordHelper
{
    private static readonly PasswordHasher<object> Hasher = new();
    private static readonly object HashUser = new();

    /// <summary>Returns a salted hash of the password.</summary>
    public static string Hash(string password) => Hasher.HashPassword(HashUser, password);

    /// <summary>True if the password matches the stored hash.</summary>
    public static bool Verify(string storedHash, string password)
    {
        var result = Hasher.VerifyHashedPassword(HashUser, storedHash, password);
        return result != PasswordVerificationResult.Failed;
    }
}
