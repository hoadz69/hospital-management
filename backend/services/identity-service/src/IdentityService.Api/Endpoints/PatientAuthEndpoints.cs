using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Identity;
using IdentityService.Application.PatientAuth;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace IdentityService.Api.Endpoints;

/// <summary>
/// Public Minimal API endpoints cho đăng ký, đăng nhập, quên mật khẩu và xác thực OTP bệnh nhân theo tenant.
/// </summary>
public static class PatientAuthEndpoints
{
    public static IEndpointRouteBuilder MapPatientAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/public/tenants/{tenantId:guid}/auth")
            .WithTags("Patient Auth")
            .AllowPlatformScope()
            .AllowAnonymous();

        group.MapPost("/register", async (
            Guid tenantId,
            PatientRegisterRequest request,
            PatientAuthHandler handler,
            CancellationToken ct) => ToOkResult(await handler.RegisterAsync(tenantId, request, ct)))
            .WithName("PatientRegister")
            .WithSummary("Registers a patient account, resolves customer patient_id and issues a 6-digit OTP challenge.");

        group.MapPost("/login", async (
            Guid tenantId,
            PatientLoginRequest request,
            PatientAuthHandler handler,
            CancellationToken ct) => ToOkResult(await handler.LoginAsync(tenantId, request, ct)))
            .WithName("PatientLogin")
            .WithSummary("Authenticates a patient account and issues a JWT containing patient_id and role=patient.");

        group.MapPost("/forgot-password", async (
            Guid tenantId,
            PatientForgotPasswordRequest request,
            PatientAuthHandler handler,
            CancellationToken ct) => ToOkResult(await handler.ForgotPasswordAsync(tenantId, request, ct)))
            .WithName("PatientForgotPassword")
            .WithSummary("Creates a password_reset OTP challenge with anti-enumeration safe response.");

        group.MapPost("/verify-otp", async (
            Guid tenantId,
            PatientVerifyOtpRequest request,
            PatientAuthHandler handler,
            CancellationToken ct) => ToOkResult(await handler.VerifyOtpAsync(tenantId, request, ct)))
            .WithName("PatientVerifyOtp")
            .WithSummary("Verifies a 6-digit OTP challenge, enforces max 5 attempts/expiry and issues JWT on register_verify.");

        return endpoints;
    }

    private static IResult ToOkResult<T>(Result<T> result)
    {
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Ok(result.Value)
            : ToErrorResult(result.Error);
    }

    private static IResult ToErrorResult(Error error)
    {
        return error.Code switch
        {
            "identity.patient_auth.validation" or "identity.patient_otp.validation"
                => HttpResults.ValidationProblem(ToValidationDetails(error)),
            "identity.patient_auth.email_exists"
                => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status409Conflict, title: error.Code),
            "identity.patient_auth.invalid_credentials"
                => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status401Unauthorized, title: error.Code),
            "identity.patient_auth.patient_link_unavailable"
                => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status503ServiceUnavailable, title: error.Code),
            _ => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code)
        };
    }

    private static IDictionary<string, string[]> ToValidationDetails(Error error)
    {
        return error.Details is null
            ? new Dictionary<string, string[]> { ["request"] = [error.Message] }
            : error.Details.ToDictionary(pair => pair.Key, pair => pair.Value);
    }
}
