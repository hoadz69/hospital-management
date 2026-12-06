using ApiGateway.Application.Identity;
using ClinicSaaS.Contracts.Identity;
using System.Net.Http.Json;

namespace ApiGateway.Infrastructure.Identity;

/// <summary>
/// HTTP client forward-only tu API Gateway sang Identity Service.
/// </summary>
public sealed class IdentityServiceClient : IIdentityServiceClient
{
    private const string CorrelationIdHeaderName = "X-Correlation-Id";

    private readonly HttpClient _httpClient;

    /// <summary>
    /// Khoi tao client voi HttpClient da cau hinh base address trong DI.
    /// </summary>
    /// <param name="httpClient">HttpClient typed client tro toi Identity Service.</param>
    public IdentityServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> CompletePasswordSetupAsync(
        CompletePasswordSetupRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "/api/identity/password-setup/complete")
        {
            Content = JsonContent.Create(request)
        };
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            message.Headers.TryAddWithoutValidation(CorrelationIdHeaderName, correlationId);
        }

        return _httpClient.SendAsync(message, cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> ClinicAdminLoginAsync(
        ClinicAdminLoginRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "/api/identity/clinic-admin/login")
        {
            Content = JsonContent.Create(request)
        };
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            message.Headers.TryAddWithoutValidation(CorrelationIdHeaderName, correlationId);
        }

        return _httpClient.SendAsync(message, cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> PatientRegisterAsync(
        Guid tenantId,
        PatientRegisterRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        return SendPublicPatientAuthAsync(
            $"/api/public/tenants/{tenantId:D}/auth/register",
            request,
            correlationId,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> PatientLoginAsync(
        Guid tenantId,
        PatientLoginRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        return SendPublicPatientAuthAsync(
            $"/api/public/tenants/{tenantId:D}/auth/login",
            request,
            correlationId,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> PatientForgotPasswordAsync(
        Guid tenantId,
        PatientForgotPasswordRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        return SendPublicPatientAuthAsync(
            $"/api/public/tenants/{tenantId:D}/auth/forgot-password",
            request,
            correlationId,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> PatientVerifyOtpAsync(
        Guid tenantId,
        PatientVerifyOtpRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        return SendPublicPatientAuthAsync(
            $"/api/public/tenants/{tenantId:D}/auth/verify-otp",
            request,
            correlationId,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> RefreshTokenAsync(
        RefreshTokenRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        return SendPublicPatientAuthAsync(
            "/api/identity/token/refresh",
            request,
            correlationId,
            cancellationToken);
    }

    private Task<HttpResponseMessage> SendPublicPatientAuthAsync<TRequest>(
        string path,
        TRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(request)
        };
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            message.Headers.TryAddWithoutValidation(CorrelationIdHeaderName, correlationId);
        }

        return _httpClient.SendAsync(message, cancellationToken);
    }
}
