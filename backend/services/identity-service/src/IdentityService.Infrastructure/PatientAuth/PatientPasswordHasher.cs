using IdentityService.Application.PatientAuth;
using IdentityService.Infrastructure.Auth;

namespace IdentityService.Infrastructure.PatientAuth;

/// <summary>
/// Adapter hash và kiểm tra mật khẩu bệnh nhân dùng chung <see cref="PasswordHashing"/> (PBKDF2-SHA256).
/// </summary>
public sealed class PatientPasswordHasher : IPatientPasswordHasher
{
    public string HashPassword(string password) => PasswordHashing.HashPassword(password);

    public bool VerifyPassword(string password, string? storedHash) => PasswordHashing.VerifyPassword(password, storedHash);
}
