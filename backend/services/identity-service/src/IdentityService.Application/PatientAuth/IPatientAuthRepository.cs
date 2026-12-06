namespace IdentityService.Application.PatientAuth;

/// <summary>
/// Port persistence cho tài khoản bệnh nhân và thử thách OTP theo từng tenant.
/// </summary>
public interface IPatientAuthRepository
{
    /// <summary>
    /// Tìm tài khoản bệnh nhân theo `(tenantId, email)`.
    /// </summary>
    Task<PatientAccountRecord?> GetAccountByEmailAsync(
        Guid tenantId,
        string normalizedEmail,
        CancellationToken cancellationToken);

    /// <summary>
    /// Tìm tài khoản bệnh nhân theo `(tenantId, accountId)`.
    /// </summary>
    Task<PatientAccountRecord?> GetAccountByIdAsync(
        Guid tenantId,
        Guid accountId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Tạo tài khoản bệnh nhân mới và lưu thử thách OTP đầu tiên trong cùng transaction.
    /// </summary>
    /// <returns>`true` nếu tạo thành công; `false` nếu `(tenantId, email)` đã tồn tại.</returns>
    Task<bool> CreateAccountWithOtpAsync(
        PatientAccountRecord account,
        PatientOtpChallengeRecord challenge,
        CancellationToken cancellationToken);

    /// <summary>
    /// Cập nhật `patient_id` liên kết vào tài khoản bệnh nhân khi trước đó còn null.
    /// </summary>
    Task UpdatePatientIdAsync(
        Guid tenantId,
        Guid accountId,
        Guid patientId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Ghi nhận thời điểm đăng nhập thành công gần nhất của tài khoản bệnh nhân.
    /// </summary>
    Task UpdateLastLoginAsync(
        Guid tenantId,
        Guid accountId,
        DateTimeOffset lastLoginAtUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// Lưu một thử thách OTP mới (ví dụ `password_reset` hoặc `login_otp`).
    /// </summary>
    Task CreateOtpChallengeAsync(
        PatientOtpChallengeRecord challenge,
        CancellationToken cancellationToken);

    /// <summary>
    /// Lấy thử thách OTP chưa tiêu thụ mới nhất theo `(tenantId, recipient, purpose)`.
    /// </summary>
    Task<PatientOtpChallengeRecord?> GetLatestActiveOtpChallengeAsync(
        Guid tenantId,
        string recipient,
        string purpose,
        CancellationToken cancellationToken);

    /// <summary>
    /// Tăng số lần thử sai mã OTP cho thử thách hiện tại.
    /// </summary>
    Task IncrementOtpAttemptAsync(
        Guid tenantId,
        Guid challengeId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Hoàn tất xác thực OTP: đánh dấu challenge đã dùng, kích hoạt tài khoản hoặc cập nhật mật khẩu mới.
    /// </summary>
    Task CompleteOtpVerificationAsync(
        Guid tenantId,
        Guid challengeId,
        Guid? accountId,
        string purpose,
        string? newPasswordHash,
        Guid? resolvedPatientId,
        DateTimeOffset consumedAtUtc,
        CancellationToken cancellationToken);
}

/// <summary>
/// Bản ghi tài khoản bệnh nhân trong Identity Service.
/// </summary>
public sealed record PatientAccountRecord(
    Guid Id,
    Guid TenantId,
    Guid? PatientId,
    string FullName,
    string Email,
    string Phone,
    string PasswordHash,
    bool IsVerified,
    string Status,
    DateTimeOffset? LastLoginAtUtc,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

/// <summary>
/// Bản ghi thử thách OTP 6 chữ số (lưu SHA-256 hash) trong Identity Service.
/// </summary>
public sealed record PatientOtpChallengeRecord(
    Guid Id,
    Guid TenantId,
    Guid? AccountId,
    string Recipient,
    string Purpose,
    string OtpHash,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? ConsumedAtUtc,
    int AttemptCount,
    string DeliveryChannel,
    string OutboxStatus,
    DateTimeOffset CreatedAtUtc);
