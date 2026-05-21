using System.Security.Cryptography;

namespace IdentityService.Infrastructure.Auth;

/// <summary>
/// Helper hash và verify mật khẩu PBKDF2-SHA256 cho Identity Service.
/// </summary>
public static class PasswordHashing
{
    private const int PasswordHashIterations = 100_000;
    private const int PasswordSaltSize = 16;
    private const int PasswordHashSize = 32;
    private const string Algorithm = "pbkdf2_sha256";

    /// <summary>
    /// Hash mật khẩu plaintext thành chuỗi PBKDF2-SHA256 có kèm salt và số vòng lặp.
    /// </summary>
    /// <param name="password">Mật khẩu plaintext cần hash trước khi lưu.</param>
    /// <returns>Chuỗi hash định dạng pbkdf2_sha256$iterations$salt$hash.</returns>
    public static string HashPassword(string password)
    {
        Span<byte> salt = stackalloc byte[PasswordSaltSize];
        RandomNumberGenerator.Fill(salt);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            PasswordHashIterations,
            HashAlgorithmName.SHA256,
            PasswordHashSize);

        return string.Join(
            '$',
            Algorithm,
            PasswordHashIterations.ToString(),
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash));
    }

    /// <summary>
    /// Kiểm tra mật khẩu plaintext có khớp với stored hash PBKDF2-SHA256 hay không.
    /// </summary>
    /// <param name="password">Mật khẩu plaintext từ request login.</param>
    /// <param name="storedHash">Hash đã lưu trong read model Identity.</param>
    /// <returns>true nếu mật khẩu khớp hash; false nếu sai mật khẩu hoặc hash không hợp lệ.</returns>
    public static bool VerifyPassword(string password, string? storedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash))
        {
            return false;
        }

        var parts = storedHash.Split('$');
        if (parts.Length != 4
            || !string.Equals(parts[0], Algorithm, StringComparison.Ordinal)
            || !int.TryParse(parts[1], out var iterations)
            || iterations <= 0)
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expectedHash = Convert.FromBase64String(parts[3]);
            var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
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
        catch (ArgumentException)
        {
            return false;
        }
    }
}
