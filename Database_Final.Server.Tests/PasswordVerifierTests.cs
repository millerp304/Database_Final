using System;
using System.Security.Cryptography;
using System.Text;
using Database_Final.Server.Security;
using Xunit;

namespace Database_Final.Server.Tests;

public sealed class PasswordVerifierTests
{
    private readonly PasswordHasher _passwordHasher = new();
    private readonly PasswordVerifier _passwordVerifier = new();

    [Fact]
    public void Verify_ReturnsTrue_ForPlainTextMatch()
    {
        var result = _passwordVerifier.Verify("password123", "password123");

        Assert.True(result);
    }

    [Fact]
    public void Verify_ReturnsFalse_ForPlainTextMismatch()
    {
        var result = _passwordVerifier.Verify("password123", "wrong-password");

        Assert.False(result);
    }

    [Fact]
    public void Verify_ReturnsTrue_ForValidPbkdf2Hash()
    {
        var hash = CreatePbkdf2Hash("secret-value");

        var result = _passwordVerifier.Verify("secret-value", hash);

        Assert.True(result);
    }

    [Fact]
    public void Verify_ReturnsFalse_ForWrongPbkdf2Password()
    {
        var hash = CreatePbkdf2Hash("secret-value");

        var result = _passwordVerifier.Verify("invalid", hash);

        Assert.False(result);
    }

    [Fact]
    public void Verify_ReturnsTrue_ForPasswordHasherRoundTrip()
    {
        var hash = _passwordHasher.Hash("shift-secret-123");

        var result = _passwordVerifier.Verify("shift-secret-123", hash);

        Assert.True(result);
    }

    private static string CreatePbkdf2Hash(string password)
    {
        const int iterations = 5000;
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            32);

        return $"pbkdf2${iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }
}
