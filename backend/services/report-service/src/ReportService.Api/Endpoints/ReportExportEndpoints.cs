using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Reports;
using ClinicSaaS.Contracts.Security;
using ReportService.Application.Reports;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ReportService.Api.Endpoints;

/// <summary>
/// HTTP endpoints tenant-scoped cho Report Service export audit.
/// </summary>
public static class ReportExportEndpoints
{
    /// <summary>
    /// Map report export audit routes cho Clinic Admin trong đúng tenant.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của Report Service.</param>
    /// <returns>Endpoint route builder sau khi map report routes.</returns>
    public static IEndpointRouteBuilder MapReportExportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/reports/export-requests")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

        // Đọc lịch sử export audit gần nhất; route này không tạo file hay gọi provider export.
        group.MapGet("/", async (
            Guid tenantId,
            int? limit,
            ReportExportHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.ListExportRequestsAsync(tenantId, limit ?? 5, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("ListReportExportRequests");

        // Đọc chi tiết một export audit row; route này không tạo file hoặc gọi provider export.
        group.MapGet("/{exportRequestId:guid}", async (
            Guid tenantId,
            Guid exportRequestId,
            ReportExportHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.GetExportRequestAsync(tenantId, exportRequestId, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("GetReportExportRequest");

        // Ghi nhận export request provider-free; UI vẫn tự tải CSV local trong slice hiện tại.
        group.MapPost("/", async (
            Guid tenantId,
            ReportExportRequest request,
            ReportExportHandler handler,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var result = await handler.RegisterExportRequestAsync(
                tenantId,
                request,
                ResolveActorId(httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current),
                httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault(),
                ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Accepted($"/api/tenants/{tenantId}/reports/export-requests/{result.Value.Id}", result.Value)
                : ToErrorResult(result.Error);
        }).WithName("RegisterReportExportRequest");

        return endpoints;
    }

    private static IResult ToErrorResult(ClinicSaaS.BuildingBlocks.Results.Error error)
    {
        return error.Code switch
        {
            "reports.validation" => HttpResults.ValidationProblem(error.Details?.ToDictionary(
                item => item.Key,
                item => item.Value) ?? new Dictionary<string, string[]>
            {
                ["request"] = [error.Message]
            }),
            "reports.not_found" => HttpResults.NotFound(new { error = error.Code, message = error.Message }),
            "reports.audit_reason_required" => HttpResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["auditReason"] = [error.Message]
            }),
            "reports.invalid_file_name" => HttpResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["fileName"] = [error.Message]
            }),
            "reports.invalid_report_key" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code),
            "reports.invalid_range_key" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code),
            "reports.invalid_format" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code),
            _ => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code)
        };
    }

    private static ValueTask<object?> EnsureTenantRouteMatchesContextAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var routeTenantId = context.HttpContext.Request.RouteValues["tenantId"]?.ToString();
        var tenantContextAccessor = context.HttpContext.RequestServices.GetRequiredService<ITenantContextAccessor>();

        if (!string.Equals(routeTenantId, tenantContextAccessor.Current.TenantId, StringComparison.OrdinalIgnoreCase))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Tenant context does not match the tenant route parameter.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Tenant scope mismatch"));
        }

        return next(context);
    }

    private static ValueTask<object?> RequireClinicAdminWhenRoleIsPresentAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (!allowPlaceholderHeaders)
        {
            if (!userContext.IsAuthenticated || userContext.Roles.Count == 0)
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Authenticated JWT is required for tenant Report endpoints.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication required"));
            }

            if (userContext.HasRole(RoleNames.Patient) || !userContext.HasRole(RoleNames.ClinicAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Clinic Admin role is required for tenant Report endpoints.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Clinic role required"));
            }

            return next(context);
        }

        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(clinicRoleHeader);
        var headerIsClinicAdmin = IsClinicAdminRole(clinicRoleHeader);

        if ((headerHasRole && !headerIsClinicAdmin)
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.ClinicAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Clinic Admin role is required for tenant Report endpoints.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Clinic role required"));
        }

        return next(context);
    }

    private static bool IsClinicAdminRole(string? role)
    {
        return string.Equals(role, RoleNames.ClinicAdmin, StringComparison.Ordinal)
            || string.Equals(role, "ClinicAdmin", StringComparison.Ordinal);
    }

    private static string? ResolveActorId(UserContext userContext)
    {
        if (!string.IsNullOrWhiteSpace(userContext.UserId))
            return userContext.UserId;
        if (!string.IsNullOrWhiteSpace(userContext.Email))
            return userContext.Email;
        return null;
    }
}
