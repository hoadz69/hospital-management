using IdentityService.Application.PatientAuth;

namespace IdentityService.Infrastructure.PatientAuth;

/// <summary>
/// Cấu hình delivery và ngưỡng xác thực OTP cho Patient Auth.
/// </summary>
public sealed record PatientOtpDeliveryOptions : IPatientOtpDeliveryPolicy
{
    /// <summary>
    /// Tên section cấu hình cho Patient OTP delivery.
    /// </summary>
    public const string SectionName = "IdentityService:PatientOtp";

    /// <summary>
    /// Chỉ bật khi đã cấu hình provider SMS/SMTP thật; khi `false`, dev-sandbox trả về `devSandboxOtp`.
    /// </summary>
    public bool ExternalProviderEnabled { get; init; } = false;

    /// <summary>
    /// Thời hạn hiệu lực mặc định của mã OTP.
    /// </summary>
    public TimeSpan OtpTtl { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Số lần nhập sai OTP tối đa cho mỗi challenge.
    /// </summary>
    public int MaxAttempts { get; init; } = 5;
}
