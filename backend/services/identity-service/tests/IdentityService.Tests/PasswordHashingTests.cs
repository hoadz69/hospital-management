using IdentityService.Infrastructure.Auth;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Unit test cho helper hash mật khẩu PBKDF2 của Identity Service.
/// </summary>
public sealed class PasswordHashingTests
{
    [Fact]
    public void HashPassword_CreatesPbkdf2Sha256HashThatCanBeVerified()
    {
        var hash = PasswordHashing.HashPassword("StrongPassword!2026");

        Assert.StartsWith("pbkdf2_sha256$100000$", hash, StringComparison.Ordinal);
        Assert.True(PasswordHashing.VerifyPassword("StrongPassword!2026", hash));
        Assert.False(PasswordHashing.VerifyPassword("WrongPassword!2026", hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-pbkdf2")]
    [InlineData("pbkdf2_sha256$abc$salt$hash")]
    [InlineData("pbkdf2_sha256$100000$not-base64$hash")]
    public void VerifyPassword_InvalidStoredHash_ReturnsFalse(string storedHash)
    {
        Assert.False(PasswordHashing.VerifyPassword("StrongPassword!2026", storedHash));
    }
}
