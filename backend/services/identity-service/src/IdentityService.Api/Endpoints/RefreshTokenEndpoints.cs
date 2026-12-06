using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Identity;
using IdentityService.Application.Auth;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace IdentityService.Api.Endpoints;

/// <summary>
/// Public Minimal API endpoint cho xoay vòng refresh token (`POST /api/identity/token/refresh`).
/// </summary>
public static class RefreshTokenEndpoints
{
    public static IEndpointRouteBuilder MapRefreshTokenEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/identity/token/refresh", async (
            RefreshTokenRequest request,
            RefreshTokenHandler handler,
            CancellationToken ct) => ToOkResult(await handler.RefreshAsync(request, ct)))
            .WithTags("Identity")
            .AllowPlatformScope()
            .AllowAnonymous()
            .WithName("IdentityRefreshToken")
            .WithSummary("Rotates an active refresh token and issues a fresh access token and refresh token.");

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
            "identity.refresh_token.validation" => HttpResults.ValidationProblem(ToValidationDetails(error)),
            "identity.refresh_token.invalid"
                or "identity.refresh_token.revoked"
                or "identity.refresh_token.expired"
                or "identity.refresh_token.subject_inactive"
                or "identity.refresh_token.patient_unlinked"
                => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status401Unauthorized, title: error.Code),
            "identity.refresh_token.issuer_disabled"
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
