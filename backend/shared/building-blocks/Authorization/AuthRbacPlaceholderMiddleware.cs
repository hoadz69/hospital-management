using System.Security.Claims;
using System.Text;
using System.Text.Json;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Security;
using ClinicSaaS.Contracts.Tenancy;
using Microsoft.AspNetCore.Http;

namespace ClinicSaaS.BuildingBlocks.Authorization;

/// <summary>
/// Middleware đọc metadata RBAC và tạo user context placeholder, chưa enforce auth thật.
/// </summary>
/// <param name="next">Middleware kế tiếp trong ASP.NET Core pipeline.</param>
public class AuthRbacPlaceholderMiddleware(RequestDelegate next)
{
    /// <summary>
    /// Key lưu context RBAC placeholder trong HttpContext.Items.
    /// </summary>
    public const string ContextItemKey = "ClinicSaaS.AuthRbacPlaceholder";

    /// <summary>
    /// Tạo context RBAC placeholder để endpoint/system endpoint có thể inspect.
    /// </summary>
    /// <param name="context">HttpContext của request hiện tại.</param>
    /// <param name="tenantContextAccessor">Accessor chứa tenant context đã resolve trước đó.</param>
    /// <param name="userContextAccessor">Accessor dùng để lưu user context placeholder cho các layer phía sau.</param>
    /// <returns>Task hoàn tất khi middleware kế tiếp xử lý xong.</returns>
    public async Task InvokeAsync(
        HttpContext context,
        ITenantContextAccessor tenantContextAccessor,
        IUserContextAccessor userContextAccessor)
    {
        var endpoint = context.GetEndpoint();
        var requiredRoles = endpoint?.Metadata
            .GetOrderedMetadata<RequiredRoleMetadata>()
            .SelectMany(metadata => metadata.Roles)
            .Distinct(StringComparer.Ordinal)
            .ToArray() ?? [];
        var requiredPermissions = endpoint?.Metadata
            .GetOrderedMetadata<RequiredPermissionMetadata>()
            .SelectMany(metadata => metadata.Permissions)
            .Distinct(StringComparer.Ordinal)
            .ToArray() ?? [];
        var tenantScope = endpoint?.Metadata.GetMetadata<TenantScopeMetadata>()?.Scope
            ?? TenantEndpointScope.Unspecified;
        var userContext = ResolveUserContext(context, tenantContextAccessor.Current);

        userContextAccessor.SetCurrent(userContext);
        context.Items[ContextItemKey] = new AuthRbacPlaceholderContext(
            endpoint?.DisplayName,
            tenantScope.ToString(),
            requiredRoles,
            requiredPermissions,
            userContext,
            HasRequiredRoles: requiredRoles.Length == 0 || requiredRoles.All(userContext.HasRole),
            HasRequiredPermissions: requiredPermissions.Length == 0 || requiredPermissions.All(userContext.HasPermission),
            HasRequiredTenantContext: tenantScope != TenantEndpointScope.Tenant || tenantContextAccessor.HasTenant,
            "metadata-only-placeholder-not-enforced");

        await next(context);
    }

    private static UserContext ResolveUserContext(HttpContext context, TenantContext tenantContext)
    {
        var user = context.User;
        var roles = ReadClaimValues(user, ClaimTypes.Role, "role", "roles").ToArray();
        var permissions = ReadClaimValues(user, "permission", "permissions", "scope", "scp").ToArray();
        var userId = FirstClaimValue(user, ClaimTypes.NameIdentifier, "sub", "user_id");
        var email = FirstClaimValue(user, ClaimTypes.Email, "email");
        var resolvedFromBearer = false;

        if (roles.Length == 0
            || permissions.Length == 0
            || string.IsNullOrWhiteSpace(userId)
            || string.IsNullOrWhiteSpace(email))
        {
            var bearerClaims = TryReadBearerPayloadClaims(context);
            if (bearerClaims is not null)
            {
                if (roles.Length == 0 && bearerClaims.Roles.Length > 0)
                {
                    roles = bearerClaims.Roles;
                    resolvedFromBearer = true;
                }

                if (permissions.Length == 0 && bearerClaims.Permissions.Length > 0)
                {
                    permissions = bearerClaims.Permissions;
                    resolvedFromBearer = true;
                }

                if (string.IsNullOrWhiteSpace(userId) && !string.IsNullOrWhiteSpace(bearerClaims.UserId))
                {
                    userId = bearerClaims.UserId;
                    resolvedFromBearer = true;
                }

                if (string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(bearerClaims.Email))
                {
                    email = bearerClaims.Email;
                    resolvedFromBearer = true;
                }
            }
        }

        var tenant = tenantContext.HasTenant
            ? new TenantReference(tenantContext.TenantId!, tenantContext.TenantId!)
            : null;

        if (string.IsNullOrWhiteSpace(userId)
            && string.IsNullOrWhiteSpace(email)
            && roles.Length == 0
            && permissions.Length == 0
            && tenant is null)
        {
            return UserContext.Anonymous;
        }

        return new UserContext(
            userId,
            email,
            tenant,
            roles,
            permissions,
            user.Identity?.IsAuthenticated == true,
            Source: resolvedFromBearer ? "jwt-bearer-placeholder" : "http-context-claims-placeholder");
    }

    private static string? FirstClaimValue(ClaimsPrincipal user, params string[] claimTypes)
    {
        return claimTypes
            .Select(claimType => user.FindFirst(claimType)?.Value)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
    }

    private static IEnumerable<string> ReadClaimValues(ClaimsPrincipal user, params string[] claimTypes)
    {
        return claimTypes
            .SelectMany(claimType => user.FindAll(claimType))
            .SelectMany(claim => claim.Value.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.Ordinal);
    }

    private static BearerPayloadClaims? TryReadBearerPayloadClaims(HttpContext context)
    {
        var authorization = context.Request.Headers.Authorization.FirstOrDefault();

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
            var payloadJson = Encoding.UTF8.GetString(DecodeBase64Url(parts[1]));
            using var payload = JsonDocument.Parse(payloadJson);

            if (payload.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var root = payload.RootElement;
            var roles = ReadJsonClaimValues(root, "role", "roles", ClaimTypes.Role);
            var permissions = ReadJsonClaimValues(root, "permission", "permissions", "scope", "scp");
            var userId = FirstJsonClaimValue(root, "sub", "user_id", ClaimTypes.NameIdentifier);
            var email = FirstJsonClaimValue(root, "email", ClaimTypes.Email);

            return new BearerPayloadClaims(userId, email, roles, permissions);
        }
        catch (FormatException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static string? FirstJsonClaimValue(JsonElement root, params string[] claimNames)
    {
        foreach (var claimName in claimNames)
        {
            if (root.TryGetProperty(claimName, out var element)
                && element.ValueKind == JsonValueKind.String)
            {
                var value = element.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value.Trim();
                }
            }
        }

        return null;
    }

    private static string[] ReadJsonClaimValues(JsonElement root, params string[] claimNames)
    {
        var values = new List<string>();

        foreach (var claimName in claimNames)
        {
            if (!root.TryGetProperty(claimName, out var element))
            {
                continue;
            }

            if (element.ValueKind == JsonValueKind.String)
            {
                AddSplitClaimTokens(element.GetString(), values);
            }
            else if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        AddSplitClaimTokens(item.GetString(), values);
                    }
                }
            }
        }

        return values
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    private static void AddSplitClaimTokens(string? rawValue, List<string> target)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return;
        }

        var tokens = rawValue.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var token in tokens)
        {
            if (!string.IsNullOrWhiteSpace(token))
            {
                target.Add(token);
            }
        }
    }

    private static byte[] DecodeBase64Url(string value)
    {
        var base64 = value.Replace('-', '+').Replace('_', '/');

        base64 = (base64.Length % 4) switch
        {
            0 => base64,
            2 => base64 + "==",
            3 => base64 + "=",
            _ => throw new FormatException("Invalid base64url payload length.")
        };

        return Convert.FromBase64String(base64);
    }

    private sealed record BearerPayloadClaims(
        string? UserId,
        string? Email,
        string[] Roles,
        string[] Permissions);
}
