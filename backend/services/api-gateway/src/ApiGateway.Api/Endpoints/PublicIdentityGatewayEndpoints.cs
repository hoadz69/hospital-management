using ApiGateway.Application.Identity;
using ApiGateway.Application.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Identity;
using ClinicSaaS.Observability.Correlation;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// Public Identity routes cho cac flow khong can tenant header nhu dat mat khau tu invite.
/// </summary>
public static class PublicIdentityGatewayEndpoints
{
    /// <summary>
    /// Map public Identity endpoints tai API Gateway.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder cua API Gateway.</param>
    /// <returns>Endpoint route builder sau khi map public Identity routes.</returns>
    public static IEndpointRouteBuilder MapPublicIdentityGatewayEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/identity/password-setup/complete", async (
            CompletePasswordSetupRequest request,
            IIdentityServiceClient identityServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await identityServiceClient.CompletePasswordSetupAsync(
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .AllowPlatformScope()
            .WithTags("Public Identity")
            .WithName("ApiGatewayCompletePasswordSetup")
            .WithSummary("Forwards public invite password setup completion to Identity Service.");

        endpoints.MapPost("/api/identity/clinic-admin/login", async (
            ClinicAdminLoginRequest request,
            IIdentityServiceClient identityServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await identityServiceClient.ClinicAdminLoginAsync(
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .AllowPlatformScope()
            .WithTags("Public Identity")
            .WithName("ApiGatewayClinicAdminLogin")
            .WithSummary("Forwards provider-free Clinic Admin login to Identity Service.");

        endpoints.MapPost("/api/identity/token/refresh", async (
            RefreshTokenRequest request,
            IIdentityServiceClient identityServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await identityServiceClient.RefreshTokenAsync(
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .AllowPlatformScope()
            .AllowAnonymous()
            .WithMetadata(new PublicAnonymousForwardingMetadata())
            .WithTags("Public Identity")
            .WithName("ApiGatewayRefreshToken")
            .WithSummary("Forwards refresh token rotation to Identity Service.");

        var patientAuth = endpoints.MapGroup("/api/public/tenants/{tenantId:guid}/auth")
            .AllowPlatformScope()
            .AllowAnonymous()
            .WithMetadata(new PublicAnonymousForwardingMetadata())
            .WithTags("Public Patient Auth");

        patientAuth.MapPost("/register", async (
            Guid tenantId,
            PatientRegisterRequest request,
            IIdentityServiceClient identityServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await identityServiceClient.PatientRegisterAsync(
                    tenantId,
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("ApiGatewayPatientRegister")
            .WithSummary("Forwards patient registration and OTP issuance to Identity Service.");

        patientAuth.MapPost("/login", async (
            Guid tenantId,
            PatientLoginRequest request,
            IIdentityServiceClient identityServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await identityServiceClient.PatientLoginAsync(
                    tenantId,
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("ApiGatewayPatientLogin")
            .WithSummary("Forwards patient login to Identity Service.");

        patientAuth.MapPost("/forgot-password", async (
            Guid tenantId,
            PatientForgotPasswordRequest request,
            IIdentityServiceClient identityServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await identityServiceClient.PatientForgotPasswordAsync(
                    tenantId,
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("ApiGatewayPatientForgotPassword")
            .WithSummary("Forwards patient forgot-password OTP generation to Identity Service.");

        patientAuth.MapPost("/verify-otp", async (
            Guid tenantId,
            PatientVerifyOtpRequest request,
            IIdentityServiceClient identityServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await identityServiceClient.PatientVerifyOtpAsync(
                    tenantId,
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("ApiGatewayPatientVerifyOtp")
            .WithSummary("Forwards patient OTP verification to Identity Service.");

        return endpoints;
    }

    private static string? GetCorrelationId(HttpContext httpContext)
    {
        return httpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var value)
            ? value as string
            : httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName].FirstOrDefault();
    }

    private static async Task<IResult> ToGatewayResultAsync(
        HttpResponseMessage response,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        if (response.Headers.Location is not null)
        {
            httpContext.Response.Headers.Location = response.Headers.Location.ToString();
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrEmpty(body))
        {
            return HttpResults.StatusCode((int)response.StatusCode);
        }

        var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/json";
        return HttpResults.Content(body, contentType, statusCode: (int)response.StatusCode);
    }
}
