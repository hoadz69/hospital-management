using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Identity;
using IdentityService.Application.Auth;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace IdentityService.Api.Endpoints;

/// <summary>
/// Minimal API endpoints cho Clinic Admin login provider-free.
/// </summary>
public static class ClinicAdminLoginEndpoints
{
    /// <summary>
    /// Map route public login Clinic Admin trong Identity Service.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của Identity Service.</param>
    /// <returns>Endpoint route builder sau khi map route login.</returns>
    public static IEndpointRouteBuilder MapClinicAdminLoginEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/identity/clinic-admin/login", async (
            ClinicAdminLoginRequest request,
            ClinicAdminLoginHandler handler,
            CancellationToken ct) => ToOkResult(await handler.LoginAsync(request, ct)))
            .WithTags("Identity")
            .AllowAnonymous()
            .WithName("ClinicAdminLogin")
            .WithSummary("Authenticates an active Clinic Admin with placeholder RBAC mode.");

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
            "identity.clinic_admin_login.validation" => HttpResults.ValidationProblem(ToValidationDetails(error)),
            "identity.clinic_admin_login.invalid_credentials" => HttpResults.Problem(
                error.Message,
                statusCode: StatusCodes.Status400BadRequest,
                title: error.Code),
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
