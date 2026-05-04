using System.Security.Cryptography;
using System.Text;

namespace Database_Final.Server.Security;

public interface IPasswordHasher
{
    string Hash(string password);
}

public interface IPasswordVerifier
{
    bool Verify(string providedPassword, string storedHash);
}

public sealed class PasswordHasher : IPasswordHasher
{
    private const int DefaultIterations = 100_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            DefaultIterations,
            HashAlgorithmName.SHA256,
            HashSize);

        return $"pbkdf2${DefaultIterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }
}

public sealed class PasswordVerifier : IPasswordVerifier
{
    public bool Verify(string providedPassword, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(providedPassword) || string.IsNullOrWhiteSpace(storedHash))
        {
            return false;
        }

        if (storedHash.StartsWith("pbkdf2$", StringComparison.OrdinalIgnoreCase))
        {
            return VerifyPbkdf2(providedPassword, storedHash);
        }

        return string.Equals(providedPassword, storedHash, StringComparison.Ordinal);
    }

    private static bool VerifyPbkdf2(string providedPassword, string storedHash)
    {
        var pieces = storedHash.Split('$', StringSplitOptions.RemoveEmptyEntries);
        if (pieces.Length != 4 || !int.TryParse(pieces[1], out var iterations) || iterations <= 0)
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(pieces[2]);
            var expectedHash = Convert.FromBase64String(pieces[3]);

            var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(providedPassword),
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
