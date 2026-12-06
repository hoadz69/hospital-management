namespace IdentityService.Application.PatientAuth;

/// <summary>
/// Port phát JWT access token cho tài khoản bệnh nhân (`role = "patient"`, `patient_id`, `tenant_id`, `sub`, `email`).
/// </summary>
public interface IPatientTokenIssuer
{
    /// <summary>
    /// Phát JWT access token cho tài khoản bệnh nhân đã có `patient_id`.
    /// </summary>
    Task<PatientIssuedToken> IssueAsync(
        PatientAccountRecord account,
        CancellationToken cancellationToken);
}

/// <summary>
/// Kết quả phát JWT cho bệnh nhân.
/// </summary>
public sealed record PatientIssuedToken(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAtUtc,
    string AuthMode,
    string ClaimsMode);

/// <summary>
/// Port hash và kiểm tra mật khẩu ở tầng Application để giữ sạch phụ thuộc Infrastructure.
/// </summary>
public interface IPatientPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string? storedHash);
}

/// <summary>
/// Chính sách gửi và hết hạn OTP cho Patient Auth.
/// </summary>
public interface IPatientOtpDeliveryPolicy
{
    bool ExternalProviderEnabled { get; }
    TimeSpan OtpTtl { get; }
    int MaxAttempts { get; }
}
