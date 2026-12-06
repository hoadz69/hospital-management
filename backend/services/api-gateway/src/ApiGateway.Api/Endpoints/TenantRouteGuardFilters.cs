using System.Text;
using System.Text.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// Endpoint filters dung chung cho cac route gateway tenant-scoped va owner-scoped.
/// </summary>
internal static class TenantRouteGuardFilters
{
    /// <summary>
    /// Chan request neu tenant trong route khong khop tenant context da resolve.
    /// </summary>
    /// <param name="context">Context filter cua endpoint dang xu ly.</param>
    /// <param name="next">Filter ke tiep trong pipeline.</param>
    /// <returns>Ket qua 403 khi mismatch, hoac chuyen tiep den endpoint khi hop le.</returns>
    public static ValueTask<object?> EnsureTenantRouteMatchesContextAsync(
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

    /// <summary>
    /// Chan role khac Clinic Admin (bao gom RoleNames.Patient) tren cac route quan tri phong kham.
    /// </summary>
    /// <param name="context">Context filter cua endpoint dang xu ly.</param>
    /// <param name="next">Filter ke tiep trong pipeline.</param>
    /// <returns>Ket qua 403 khi role sai, hoac chuyen tiep den endpoint khi hop le.</returns>
    public static ValueTask<object?> RequireClinicAdminWhenRoleIsPresentAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (!allowPlaceholderHeaders)
        {
            if (!userContext.IsAuthenticated
                || userContext.HasRole(RoleNames.Patient)
                || !userContext.HasRole(RoleNames.ClinicAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Authenticated Clinic Admin JWT is required for tenant gateway endpoints.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Clinic role required"));
            }

            return next(context);
        }

        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(clinicRoleHeader);
        var headerIsClinicAdmin = IsClinicAdminRole(clinicRoleHeader);
        var isPatientRole = userContext.HasRole(RoleNames.Patient)
            || IsPatientRole(clinicRoleHeader)
            || IsPatientRole(ownerRoleHeader);

        var hasClinicAdminRole = headerIsClinicAdmin || userContext.HasRole(RoleNames.ClinicAdmin);

        if (isPatientRole
            || !hasClinicAdminRole
            || (headerHasRole && !headerIsClinicAdmin)
            || (!string.IsNullOrWhiteSpace(ownerRoleHeader) && !IsClinicAdminRole(ownerRoleHeader))
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.ClinicAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Clinic Admin role is required for tenant gateway endpoints.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Clinic role required"));
        }

        return next(context);
    }

    /// <summary>
    /// Chan RoleNames.Patient va cac role khac Owner Super Admin khi co role tren route platform `/api/tenants` hoac `/api/templates`.
    /// </summary>
    public static ValueTask<object?> RequireOwnerWhenRoleIsPresentAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (!allowPlaceholderHeaders)
        {
            if (!userContext.IsAuthenticated
                || userContext.HasRole(RoleNames.Patient)
                || !userContext.HasRole(RoleNames.OwnerSuperAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Authenticated Owner Super Admin JWT is required for platform gateway endpoints.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Owner role required"));
            }

            return next(context);
        }

        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var hasOwnerHeader = !string.IsNullOrWhiteSpace(ownerRoleHeader);
        var hasClinicHeader = !string.IsNullOrWhiteSpace(clinicRoleHeader);

        if ((hasOwnerHeader && !IsOwnerSuperAdminRole(ownerRoleHeader))
            || (hasClinicHeader && !IsOwnerSuperAdminRole(clinicRoleHeader))
            || userContext.HasRole(RoleNames.Patient)
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.OwnerSuperAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Owner Super Admin role is required for platform gateway endpoints.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Owner role required"));
        }

        return next(context);
    }

    /// <summary>
    /// Trích xuất `patient_id` từ ClaimsPrincipal hoặc Bearer JWT payload trong chế độ placeholder.
    /// </summary>
    public static string? ExtractPatientIdClaim(HttpContext httpContext)
    {
        var fromPrincipal = httpContext.User.FindFirst("patient_id")?.Value;
        if (!string.IsNullOrWhiteSpace(fromPrincipal))
        {
            return fromPrincipal.Trim();
        }

        if (ClinicJwtValidationPolicy.Resolve(httpContext).Enabled)
        {
            return null;
        }

        var authorization = httpContext.Request.Headers.Authorization.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authorization)
            || !authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authorization["Bearer ".Length..].Trim();
        var parts = token.Split('.');
        if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[1]))
        {
            return null;
        }

        try
        {
            var base64 = parts[1].Replace('-', '+').Replace('_', '/');
            base64 = (base64.Length % 4) switch
            {
                0 => base64,
                2 => base64 + "==",
                3 => base64 + "=",
                _ => throw new FormatException("Invalid base64url payload length.")
            };

            using var payload = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(base64)));
            if (payload.RootElement.ValueKind == JsonValueKind.Object
                && payload.RootElement.TryGetProperty("patient_id", out var patientElement)
                && patientElement.ValueKind == JsonValueKind.String)
            {
                return patientElement.GetString()?.Trim();
            }
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        {
            return null;
        }

        return null;
    }

    private static bool IsClinicAdminRole(string? role)
    {
        return string.Equals(role?.Trim(), RoleNames.ClinicAdmin, StringComparison.Ordinal)
            || string.Equals(role?.Trim(), "ClinicAdmin", StringComparison.Ordinal);
    }

    private static bool IsOwnerSuperAdminRole(string? role)
    {
        return string.Equals(role?.Trim(), RoleNames.OwnerSuperAdmin, StringComparison.Ordinal)
            || string.Equals(role?.Trim(), "OwnerSuperAdmin", StringComparison.Ordinal);
    }

    private static bool IsPatientRole(string? role)
    {
        return string.Equals(role?.Trim(), RoleNames.Patient, StringComparison.OrdinalIgnoreCase);
    }
}
