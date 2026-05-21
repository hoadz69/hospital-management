using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Identity;
using IdentityService.Application.Invites;
using IdentityService.Application.PasswordSetup;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace IdentityService.Api.Endpoints;

/// <summary>
/// Minimal API endpoints cho Owner Super Admin tạo Clinic Admin invite contract-stub.
/// </summary>
public static class ClinicAdminInviteEndpoints
{
    /// <summary>
    /// Map route Owner Identity invite cho luồng onboarding tenant.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của Identity Service.</param>
    /// <returns>Endpoint route builder sau khi map route invite.</returns>
    public static IEndpointRouteBuilder MapClinicAdminInviteEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/owner/tenants/{tenantId:guid}/identity/clinic-admin-invites", async (
            Guid tenantId,
            OwnerClinicAdminInviteRequest request,
            ClinicAdminInviteHandler handler,
            CancellationToken ct) => ToAcceptedResult(await handler.CreateClinicAdminInviteAsync(tenantId, request, ct)))
            .WithTags("Owner Identity")
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .RequirePermission(PermissionCodes.UsersWrite)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("CreateOwnerClinicAdminInvite")
            .WithSummary("Accepts a provider-free Clinic Admin invite request for tenant onboarding.");

        endpoints.MapPost("/api/identity/password-setup/complete", async (
            CompletePasswordSetupRequest request,
            PasswordSetupHandler handler,
            CancellationToken ct) => ToOkResult(await handler.CompletePasswordSetupAsync(request, ct)))
            .WithTags("Identity")
            .AllowAnonymous()
            .WithName("CompletePasswordSetup")
            .WithSummary("Completes first password setup for an invited Clinic Admin.");

        return endpoints;
    }

    private static IResult ToOkResult<T>(Result<T> result)
    {
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Ok(result.Value)
            : ToErrorResult(result.Error);
    }

    private static IResult ToAcceptedResult<T>(Result<T> result)
    {
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Accepted(null as string, result.Value)
            : ToErrorResult(result.Error);
    }

    private static IResult ToErrorResult(Error error)
    {
        return error.Code switch
        {
            "identity.invite.validation" => HttpResults.ValidationProblem(ToValidationDetails(error)),
            "identity.password_setup.validation" => HttpResults.ValidationProblem(ToValidationDetails(error)),
            "identity.password_setup.invalid_token" => HttpResults.Problem(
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

    private static ValueTask<object?> RequireOwnerSuperAdminAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var userContext = httpContext.RequestServices.GetService<IUserContextAccessor>()?.Current;

        if (IsOwnerSuperAdmin(ownerRoleHeader) || userContext?.HasRole(RoleNames.OwnerSuperAdmin) == true)
        {
            return next(context);
        }

        return ValueTask.FromResult<object?>(HttpResults.Problem(
            detail: "Owner Super Admin role is required for clinic admin invite.",
            statusCode: StatusCodes.Status403Forbidden,
            title: "Owner role required"));
    }

    private static bool IsOwnerSuperAdmin(string? role)
    {
        return string.Equals(role, RoleNames.OwnerSuperAdmin, StringComparison.Ordinal)
            || string.Equals(role, "OwnerSuperAdmin", StringComparison.Ordinal);
    }
}
