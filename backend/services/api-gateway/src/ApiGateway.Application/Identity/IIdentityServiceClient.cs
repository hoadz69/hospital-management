using ClinicSaaS.Contracts.Identity;

namespace ApiGateway.Application.Identity;

/// <summary>
/// Port HTTP client de API Gateway forward public Identity requests sang Identity Service.
/// </summary>
public interface IIdentityServiceClient
{
    /// <summary>
    /// Forward request dat mat khau lan dau bang invite token sang Identity Service.
    /// </summary>
    /// <param name="request">Payload token va mat khau moi tu public password setup page.</param>
    /// <param name="correlationId">Correlation ID cho tracing neu co.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu Identity Service.</returns>
    Task<HttpResponseMessage> CompletePasswordSetupAsync(
        CompletePasswordSetupRequest request,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request Clinic Admin login provider-free sang Identity Service.
    /// </summary>
    /// <param name="request">Payload tenant/email/password từ Clinic Admin login form.</param>
    /// <param name="correlationId">Correlation ID cho tracing nếu có.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ Identity Service.</returns>
    Task<HttpResponseMessage> ClinicAdminLoginAsync(
        ClinicAdminLoginRequest request,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request đăng ký tài khoản bệnh nhân theo tenant sang Identity Service.
    /// </summary>
    Task<HttpResponseMessage> PatientRegisterAsync(
        Guid tenantId,
        PatientRegisterRequest request,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request đăng nhập tài khoản bệnh nhân theo tenant sang Identity Service.
    /// </summary>
    Task<HttpResponseMessage> PatientLoginAsync(
        Guid tenantId,
        PatientLoginRequest request,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request quên mật khẩu bệnh nhân theo tenant sang Identity Service.
    /// </summary>
    Task<HttpResponseMessage> PatientForgotPasswordAsync(
        Guid tenantId,
        PatientForgotPasswordRequest request,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request xác thực OTP bệnh nhân theo tenant sang Identity Service.
    /// </summary>
    Task<HttpResponseMessage> PatientVerifyOtpAsync(
        Guid tenantId,
        PatientVerifyOtpRequest request,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request xoay vòng refresh token sang Identity Service.
    /// </summary>
    Task<HttpResponseMessage> RefreshTokenAsync(
        RefreshTokenRequest request,
        string? correlationId,
        CancellationToken cancellationToken);
}
