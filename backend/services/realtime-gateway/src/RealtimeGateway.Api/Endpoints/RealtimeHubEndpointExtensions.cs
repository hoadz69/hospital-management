using System.Security.Claims;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using RealtimeGateway.Api.Hubs;

namespace RealtimeGateway.Api.Endpoints;

/// <summary>
/// Cung cấp extension method dùng chung để đăng ký SignalR Hub và guard xác thực HTTP cho Realtime Gateway.
/// </summary>
public static class RealtimeHubEndpointExtensions
{
    /// <summary>
    /// Đường dẫn SignalR Hub phát sự kiện realtime theo từng phòng khám (tenant).
    /// </summary>
    public const string ClinicEventsHubPath = "/hubs/clinic-events";

    /// <summary>
    /// Đăng ký guard kiểm tra vai trò/xung đột RBAC trên `/hubs/clinic-events` (bao gồm `/negotiate`) và map <see cref="ClinicEventsHub"/>.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của ứng dụng hoặc test host.</param>
    /// <returns>Chính <see cref="IEndpointRouteBuilder"/> đã truyền vào để tiếp tục chain cấu hình.</returns>
    public static IEndpointRouteBuilder MapClinicRealtimeHubs(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        if (endpoints is IApplicationBuilder app)
        {
            app.Use(async (context, next) =>
            {
                if (context.Request.Path.StartsWithSegments(ClinicEventsHubPath, StringComparison.OrdinalIgnoreCase)
                    && !HttpMethods.IsOptions(context.Request.Method))
                {
                    var rejectionDetail = ValidateHubHttpAuthorization(context);
                    if (!string.IsNullOrWhiteSpace(rejectionDetail))
                    {
                        await WriteForbiddenProblemAsync(context, rejectionDetail);
                        return;
                    }
                }

                await next(context);
            });
        }

        endpoints.MapHub<ClinicEventsHub>(ClinicEventsHubPath)
            .RequireTenantContext();

        return endpoints;
    }

    private static string? ValidateHubHttpAuthorization(HttpContext context)
    {
        if (context.Items.TryGetValue(AuthRbacPlaceholderMiddleware.RoleConflictItemKey, out var conflictObj)
            && conflictObj is string conflictReason
            && !string.IsNullOrWhiteSpace(conflictReason))
        {
            return conflictReason;
        }

        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(context);
        var clinicHeaderRole = allowPlaceholderHeaders
            ? context.Request.Headers[AuthRbacPlaceholderMiddleware.ClinicRoleHeaderName].FirstOrDefault()
            : null;
        var ownerHeaderRole = allowPlaceholderHeaders
            ? context.Request.Headers[AuthRbacPlaceholderMiddleware.OwnerRoleHeaderName].FirstOrDefault()
            : null;

        if (!string.IsNullOrWhiteSpace(clinicHeaderRole)
            && !string.IsNullOrWhiteSpace(ownerHeaderRole)
            && !string.Equals(clinicHeaderRole.Trim(), ownerHeaderRole.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return $"{AuthRbacPlaceholderMiddleware.ClinicRoleHeaderName} and {AuthRbacPlaceholderMiddleware.OwnerRoleHeaderName} headers conflict.";
        }

        var userContextAccessor = context.RequestServices.GetService<IUserContextAccessor>();
        var isAuthenticated = context.User.Identity?.IsAuthenticated == true
            || userContextAccessor?.Current.IsAuthenticated == true;
        var principalRoles = ReadPrincipalRoles(context.User);
        var resolvedRoles = principalRoles.Length > 0
            ? principalRoles
            : userContextAccessor?.Current.Roles.ToArray() ?? [];

        if (!allowPlaceholderHeaders && !isAuthenticated)
        {
            return "Realtime subscription requires an authenticated JWT with role owner.super_admin or clinic.admin.";
        }

        if (resolvedRoles.Length > 0)
        {
            if (allowPlaceholderHeaders
                && !string.IsNullOrWhiteSpace(clinicHeaderRole)
                && !resolvedRoles.Contains(clinicHeaderRole.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                return $"{AuthRbacPlaceholderMiddleware.ClinicRoleHeaderName} header conflicts with JWT role claim.";
            }

            if (allowPlaceholderHeaders
                && !string.IsNullOrWhiteSpace(ownerHeaderRole)
                && !resolvedRoles.Contains(ownerHeaderRole.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                return $"{AuthRbacPlaceholderMiddleware.OwnerRoleHeaderName} header conflicts with JWT role claim.";
            }

            if (resolvedRoles.Any(role => string.Equals(role, RoleNames.PublicTenant, StringComparison.OrdinalIgnoreCase)))
            {
                return $"Role '{RoleNames.PublicTenant}' is not allowed to subscribe to clinic realtime events.";
            }

            if (resolvedRoles.Any(role => string.Equals(role, RoleNames.Patient, StringComparison.OrdinalIgnoreCase)))
            {
                return $"Role '{RoleNames.Patient}' is not allowed to subscribe to clinic realtime events.";
            }

            if (resolvedRoles.Any(IsAllowedRealtimeRole))
            {
                return null;
            }

            return $"Role '{resolvedRoles[0]}' is not allowed to subscribe to clinic realtime events.";
        }

        if (!allowPlaceholderHeaders)
        {
            return "Realtime subscription requires an authenticated JWT with role owner.super_admin or clinic.admin.";
        }

        var fallbackHeaderRole = !string.IsNullOrWhiteSpace(clinicHeaderRole)
            ? clinicHeaderRole.Trim()
            : ownerHeaderRole?.Trim();

        if (string.IsNullOrWhiteSpace(fallbackHeaderRole))
        {
            return "Realtime subscription requires role owner.super_admin or clinic.admin.";
        }

        return IsAllowedRealtimeRole(fallbackHeaderRole)
            ? null
            : $"Role '{fallbackHeaderRole}' is not allowed to subscribe to clinic realtime events.";
    }

    private static string[] ReadPrincipalRoles(ClaimsPrincipal user)
    {
        return new[] { ClaimTypes.Role, "role", "roles" }
            .SelectMany(claimType => user.FindAll(claimType))
            .SelectMany(claim => claim.Value.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static bool IsAllowedRealtimeRole(string? role)
    {
        return !string.IsNullOrWhiteSpace(role)
            && (string.Equals(role.Trim(), RoleNames.OwnerSuperAdmin, StringComparison.OrdinalIgnoreCase)
                || string.Equals(role.Trim(), RoleNames.ClinicAdmin, StringComparison.OrdinalIgnoreCase));
    }

    private static Task WriteForbiddenProblemAsync(HttpContext context, string detail)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return context.Response.WriteAsJsonAsync(new
        {
            type = "https://clinicsaas.local/problems/realtime-forbidden",
            title = "Realtime authorization failed",
            status = StatusCodes.Status403Forbidden,
            detail
        });
    }
}
