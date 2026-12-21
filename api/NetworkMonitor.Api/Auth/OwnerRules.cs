using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Api.Auth;

public static class OwnerRules
{
    public const int MinPasswordLength = 10;

    private static readonly PasswordHasher<Owner> Hasher = new();
    private static readonly Owner Nobody = new() { Username = "" };
    private static readonly string NobodysHash = Hasher.HashPassword(Nobody, "not a real password");

    public static void SetPassword(Owner owner, string password)
    {
        owner.PasswordHash = Hasher.HashPassword(owner, password);
        owner.SessionStamp = Guid.NewGuid();
    }

    public static bool IsLoginCorrect(Owner owner, string username, string password)
    {
        var nameMatches = string.Equals(owner.Username, username.Trim(), StringComparison.OrdinalIgnoreCase);

        // Check a password even when the name is wrong. Otherwise that answer comes
        // back faster, and someone could use that to guess the name.
        var hash = nameMatches ? owner.PasswordHash : NobodysHash;
        var passwordMatches = Hasher.VerifyHashedPassword(owner, hash, password) != PasswordVerificationResult.Failed;
        return nameMatches && passwordMatches;
    }

    // Returns the key itself. Only its hash gets saved, so this is the one chance to write it down.
    public static string SetNewCheckerKey(Owner owner)
    {
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        owner.CheckerKeyHash = HashKey(key);
        return key;
    }

    public static bool IsCheckerKey(Owner owner, string key) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(HashKey(key)),
            Encoding.ASCII.GetBytes(owner.CheckerKeyHash));

    // The slow hashing passwords need isn't needed here, nobody can guess 32 random bytes
    private static string HashKey(string key) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}
