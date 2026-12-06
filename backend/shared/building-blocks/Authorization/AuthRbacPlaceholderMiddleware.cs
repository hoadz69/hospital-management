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
    /// Key lưu lý do xung đột vai trò trên route hub để endpoint guard từ chối HTTP 403.
    /// </summary>
    public const string RoleConflictItemKey = "ClinicSaaS.AuthRbacRoleConflict";

    /// <summary>
    /// Header placeholder truyền vai trò clinic admin.
    /// </summary>
    public const string ClinicRoleHeaderName = "X-Clinic-Role";

    /// <summary>
    /// Header placeholder truyền vai trò owner super admin.
    /// </summary>
    public const string OwnerRoleHeaderName = "X-Owner-Role";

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
        if (HttpMethods.IsOptions(context.Request.Method))
        {
            await next(context);
            return;
        }

        var jwtOptions = ClinicJwtValidationPolicy.Resolve(context);
        var placeholderHeaderFallbackAllowed = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(context);

        JwtValidationOutcome? validationOutcome = null;
        if (jwtOptions.Enabled && context.User.Identity?.IsAuthenticated != true)
        {
            validationOutcome = ClinicJwtTokenValidator.ValidateRequestTokens(context, jwtOptions);
            if (!validationOutcome.IsValid)
            {
                await ClinicJwtTokenValidator.WriteUnauthorizedProblemAsync(
                    context,
                    validationOutcome.FailureReason ?? "Invalid JWT token.");
                return;
            }
        }
        else if (jwtOptions.Enabled
            && context.Items.TryGetValue(ClinicJwtTokenValidator.ValidationOutcomeItemKey, out var cachedOutcome)
            && cachedOutcome is JwtValidationOutcome existingOutcome)
        {
            validationOutcome = existingOutcome;
        }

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
        var userContext = ResolveUserContext(
            context,
            tenantContextAccessor.Current,
            jwtOptions,
            validationOutcome,
            placeholderHeaderFallbackAllowed,
            out var roleConflictReason);

        if (!string.IsNullOrWhiteSpace(roleConflictReason))
        {
            context.Items[RoleConflictItemKey] = roleConflictReason;
        }
        else
        {
            context.Items.Remove(RoleConflictItemKey);
        }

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
            jwtOptions.Enabled ? "jwt-validation-enabled" : "metadata-only-placeholder-not-enforced");

        await next(context);
    }

    private static UserContext ResolveUserContext(
        HttpContext context,
        TenantContext tenantContext,
        ClinicJwtValidationOptions jwtOptions,
        JwtValidationOutcome? validationOutcome,
        bool placeholderHeaderFallbackAllowed,
        out string? roleConflictReason)
    {
        roleConflictReason = null;
        var user = context.User;
        var roles = ReadClaimValues(user, ClaimTypes.Role, "role", "roles").ToArray();
        var permissions = ReadClaimValues(user, "permission", "permissions", "scope", "scp").ToArray();
        var userId = FirstClaimValue(user, ClaimTypes.NameIdentifier, "sub", "user_id");
        var email = FirstClaimValue(user, ClaimTypes.Email, "email");
        var isHubRequest = IsHubRequest(context);
        var source = validationOutcome is { HasToken: true, IsValid: true }
            ? "jwt-validated"
            : "http-context-claims-placeholder";

        JwtPayloadClaims? bearerClaims = null;
        JwtPayloadClaims? accessTokenClaims = null;

        if (jwtOptions.Enabled)
        {
            bearerClaims = FromPrincipal(validationOutcome?.BearerPrincipal);
            accessTokenClaims = isHubRequest ? FromPrincipal(validationOutcome?.HubAccessTokenPrincipal) : null;
        }
        else if (user.Identity?.IsAuthenticated != true)
        {
            bearerClaims = TryReadBearerPayloadClaims(context);
            // Chỉ đọc ?access_token= cho SignalR hub routes (/hubs*), tuyệt đối không đọc trên route thường.
            accessTokenClaims = isHubRequest ? TryReadAccessTokenQueryPayloadClaims(context) : null;

            ApplyFallbackClaims(
                bearerClaims,
                "jwt-bearer-placeholder",
                ref roles,
                ref permissions,
                ref userId,
                ref email,
                ref source);

            ApplyFallbackClaims(
                accessTokenClaims,
                "jwt-hub-access-token-placeholder",
                ref roles,
                ref permissions,
                ref userId,
                ref email,
                ref source);
        }

        if (isHubRequest)
        {
            roleConflictReason = DetectHubRoleConflict(
                context,
                roles,
                bearerClaims,
                accessTokenClaims,
                placeholderHeaderFallbackAllowed);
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
            Source: source);
    }

    private static JwtPayloadClaims? FromPrincipal(ClaimsPrincipal? principal)
    {
        if (principal is null)
        {
            return null;
        }

        return new JwtPayloadClaims(
            FirstClaimValue(principal, ClaimTypes.NameIdentifier, "sub", "user_id"),
            FirstClaimValue(principal, ClaimTypes.Email, "email"),
            ReadClaimValues(principal, ClaimTypes.Role, "role", "roles").ToArray(),
            ReadClaimValues(principal, "permission", "permissions", "scope", "scp").ToArray());
    }

    private static void ApplyFallbackClaims(
        JwtPayloadClaims? claims,
        string candidateSource,
        ref string[] roles,
        ref string[] permissions,
        ref string? userId,
        ref string? email,
        ref string source)
    {
        if (claims is null)
        {
            return;
        }

        var applied = false;

        if (roles.Length == 0 && claims.Roles.Length > 0)
        {
            roles = claims.Roles;
            applied = true;
        }

        if (permissions.Length == 0 && claims.Permissions.Length > 0)
        {
            permissions = claims.Permissions;
            applied = true;
        }

        if (string.IsNullOrWhiteSpace(userId) && !string.IsNullOrWhiteSpace(claims.UserId))
        {
            userId = claims.UserId;
            applied = true;
        }

        if (string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(claims.Email))
        {
            email = claims.Email;
            applied = true;
        }

        if (applied && string.Equals(source, "http-context-claims-placeholder", StringComparison.Ordinal))
        {
            source = candidateSource;
        }
    }

    private static string? DetectHubRoleConflict(
        HttpContext context,
        string[] resolvedJwtOrPrincipalRoles,
        JwtPayloadClaims? bearerClaims,
        JwtPayloadClaims? accessTokenClaims,
        bool placeholderHeaderFallbackAllowed)
    {
        if (bearerClaims is { Roles.Length: > 0 }
            && accessTokenClaims is { Roles.Length: > 0 }
            && !AreRoleSetsEquivalent(bearerClaims.Roles, accessTokenClaims.Roles))
        {
            return "Bearer token and access_token query carry conflicting roles.";
        }

        if (!placeholderHeaderFallbackAllowed)
        {
            // Khi khóa header placeholder (Production hoặc AllowPlaceholderHeaderFallback=false), bỏ qua hoàn toàn X-Clinic-Role / X-Owner-Role.
            return null;
        }

        var clinicHeaderRole = context.Request.Headers[ClinicRoleHeaderName].FirstOrDefault();
        var ownerHeaderRole = context.Request.Headers[OwnerRoleHeaderName].FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(clinicHeaderRole)
            && !string.IsNullOrWhiteSpace(ownerHeaderRole)
            && !string.Equals(clinicHeaderRole.Trim(), ownerHeaderRole.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return $"{ClinicRoleHeaderName} and {OwnerRoleHeaderName} headers conflict.";
        }

        if (resolvedJwtOrPrincipalRoles.Length > 0)
        {
            if (!string.IsNullOrWhiteSpace(clinicHeaderRole)
                && !resolvedJwtOrPrincipalRoles.Contains(clinicHeaderRole.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                return $"{ClinicRoleHeaderName} header conflicts with JWT role claim.";
            }

            if (!string.IsNullOrWhiteSpace(ownerHeaderRole)
                && !resolvedJwtOrPrincipalRoles.Contains(ownerHeaderRole.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                return $"{OwnerRoleHeaderName} header conflicts with JWT role claim.";
            }
        }

        return null;
    }

    private static bool AreRoleSetsEquivalent(string[] left, string[] right)
    {
        var leftSet = new HashSet<string>(left, StringComparer.OrdinalIgnoreCase);
        var rightSet = new HashSet<string>(right, StringComparer.OrdinalIgnoreCase);
        return leftSet.SetEquals(rightSet);
    }

    private static bool IsHubRequest(HttpContext context)
    {
        return context.Request.Path.StartsWithSegments(
            TenantContextMiddleware.HubPathPrefix,
            StringComparison.OrdinalIgnoreCase);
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

    private static JwtPayloadClaims? TryReadBearerPayloadClaims(HttpContext context)
    {
        var authorization = context.Request.Headers.Authorization.FirstOrDefault();

        if (string.IsNullOrWhiteSpace(authorization)
            || !authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authorization["Bearer ".Length..].Trim();
        return TryReadJwtPayloadClaims(token);
    }

    private static JwtPayloadClaims? TryReadAccessTokenQueryPayloadClaims(HttpContext context)
    {
        var token = context.Request.Query[TenantContextMiddleware.AccessTokenQueryName].FirstOrDefault();
        return string.IsNullOrWhiteSpace(token)
            ? null
            : TryReadJwtPayloadClaims(token.Trim());
    }

    private static JwtPayloadClaims? TryReadJwtPayloadClaims(string token)
    {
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

            return new JwtPayloadClaims(userId, email, roles, permissions);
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

    private sealed record JwtPayloadClaims(
        string? UserId,
        string? Email,
        string[] Roles,
        string[] Permissions);
}
