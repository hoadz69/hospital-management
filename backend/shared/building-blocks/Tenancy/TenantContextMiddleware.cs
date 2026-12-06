using System.Text;
using System.Text.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using Microsoft.AspNetCore.Http;

namespace ClinicSaaS.BuildingBlocks.Tenancy;

/// <summary>
/// Middleware resolve tenant context và chặn request tenant-scoped nếu thiếu tenant hợp lệ.
/// </summary>
/// <param name="next">Middleware kế tiếp trong ASP.NET Core pipeline.</param>
public class TenantContextMiddleware(RequestDelegate next)
{
    /// <summary>
    /// Header nội bộ dùng cho request đã biết tenant.
    /// </summary>
    public const string TenantHeaderName = "X-Tenant-Id";

    /// <summary>
    /// Claim tenant dự kiến có trong JWT khi tích hợp auth thật.
    /// </summary>
    public const string TenantClaimName = "tenant_id";

    /// <summary>
    /// Tiền tố đường dẫn dành cho các SignalR Hub được phép đọc access_token từ query string.
    /// </summary>
    public const string HubPathPrefix = "/hubs";

    /// <summary>
    /// Tên query parameter chứa JWT cho kết nối SignalR WebSocket từ trình duyệt.
    /// </summary>
    public const string AccessTokenQueryName = "access_token";

    /// <summary>
    /// Key lưu tenant context đã resolve trong HttpContext.Items để Hub invocation có thể đọc lại.
    /// </summary>
    public const string ContextItemKey = "ClinicSaaS.TenantContext";

    /// <summary>
    /// Resolve tenant context trước khi endpoint xử lý request.
    /// </summary>
    /// <param name="context">HttpContext của request hiện tại.</param>
    /// <param name="tenantContextAccessor">Accessor dùng để lưu tenant context cho các layer phía sau.</param>
    /// <returns>Task hoàn tất khi request được xử lý hoặc bị trả lỗi tenant context.</returns>
    public async Task InvokeAsync(HttpContext context, ITenantContextAccessor tenantContextAccessor)
    {
        if (HttpMethods.IsOptions(context.Request.Method))
        {
            await next(context);
            return;
        }

        var jwtOptions = ClinicJwtValidationPolicy.Resolve(context);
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

        var endpointScope = context.GetEndpoint()?.Metadata.GetMetadata<TenantScopeMetadata>()?.Scope
            ?? TenantEndpointScope.Unspecified;
        var resolution = ResolveTenantContext(context, jwtOptions, validationOutcome);

        if (!string.IsNullOrWhiteSpace(resolution.FailureReason))
        {
            await WriteTenantProblemAsync(context, StatusCodes.Status400BadRequest, resolution.FailureReason);
            return;
        }

        if (endpointScope == TenantEndpointScope.Platform)
        {
            tenantContextAccessor.SetCurrent(TenantContext.Platform);
            context.Items[ContextItemKey] = TenantContext.Platform;
            await next(context);
            return;
        }

        tenantContextAccessor.SetCurrent(resolution.TenantContext);
        context.Items[ContextItemKey] = resolution.TenantContext;

        if (endpointScope == TenantEndpointScope.Tenant && !tenantContextAccessor.HasTenant)
        {
            await WriteTenantProblemAsync(
                context,
                StatusCodes.Status400BadRequest,
                $"Tenant-scoped endpoint requires tenant context from {TenantHeaderName} or JWT claim {TenantClaimName}.");
            return;
        }

        await next(context);
    }

    private static TenantResolutionResult ResolveTenantContext(
        HttpContext context,
        ClinicJwtValidationOptions jwtOptions,
        JwtValidationOutcome? validationOutcome)
    {
        var headerTenantId = context.Request.Headers[TenantHeaderName].FirstOrDefault();
        var principalClaimTenantId = context.User.FindFirst(TenantClaimName)?.Value;
        string? bearerClaimTenantId;
        string? accessTokenClaimTenantId;

        if (jwtOptions.Enabled)
        {
            bearerClaimTenantId = validationOutcome?.BearerPrincipal?.FindFirst(TenantClaimName)?.Value;
            accessTokenClaimTenantId = IsHubRequest(context)
                ? validationOutcome?.HubAccessTokenPrincipal?.FindFirst(TenantClaimName)?.Value
                : null;
        }
        else
        {
            bearerClaimTenantId = TryReadTenantIdFromBearerTokenPlaceholder(context);
            // Chỉ đọc ?access_token= cho SignalR hub routes (/hubs*), tuyệt đối không đọc trên API thường hay ?tenantId=.
            accessTokenClaimTenantId = IsHubRequest(context)
                ? TryReadTenantIdFromAccessTokenQueryPlaceholder(context)
                : null;
        }

        if (!string.IsNullOrWhiteSpace(bearerClaimTenantId)
            && !string.IsNullOrWhiteSpace(accessTokenClaimTenantId)
            && !AreTenantIdsEquivalent(bearerClaimTenantId, accessTokenClaimTenantId))
        {
            return TenantResolutionResult.NotResolved(
                "Bearer token and access_token query carry conflicting tenant_id claims.");
        }

        var claimTenantId = FirstNonWhiteSpace(
            principalClaimTenantId,
            bearerClaimTenantId,
            accessTokenClaimTenantId);

        if (!string.IsNullOrWhiteSpace(headerTenantId)
            && !string.IsNullOrWhiteSpace(claimTenantId)
            && !AreTenantIdsEquivalent(headerTenantId, claimTenantId))
        {
            return TenantResolutionResult.NotResolved(
                $"{TenantHeaderName} does not match JWT claim {TenantClaimName}.");
        }

        if (!string.IsNullOrWhiteSpace(headerTenantId))
        {
            return TenantResolutionResult.Resolved(headerTenantId.Trim(), TenantHeaderName);
        }

        if (!string.IsNullOrWhiteSpace(principalClaimTenantId))
        {
            var source = context.User.Identity?.IsAuthenticated == true
                ? $"jwt:{TenantClaimName}:validated"
                : $"jwt:{TenantClaimName}";
            return TenantResolutionResult.Resolved(principalClaimTenantId.Trim(), source);
        }

        if (!string.IsNullOrWhiteSpace(bearerClaimTenantId))
        {
            return TenantResolutionResult.Resolved(
                bearerClaimTenantId.Trim(),
                jwtOptions.Enabled
                    ? $"jwt:{TenantClaimName}:validated"
                    : $"jwt:{TenantClaimName}:unvalidated-placeholder");
        }

        if (!string.IsNullOrWhiteSpace(accessTokenClaimTenantId))
        {
            return TenantResolutionResult.Resolved(
                accessTokenClaimTenantId.Trim(),
                jwtOptions.Enabled
                    ? $"jwt:{TenantClaimName}:hub-access-token-validated"
                    : $"jwt:{TenantClaimName}:hub-access-token-placeholder");
        }

        return TenantResolutionResult.Unresolved();
    }

    private static bool IsHubRequest(HttpContext context)
    {
        return context.Request.Path.StartsWithSegments(HubPathPrefix, StringComparison.OrdinalIgnoreCase);
    }

    private static string? FirstNonWhiteSpace(params string?[] values)
    {
        return values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
    }

    private static bool AreTenantIdsEquivalent(string left, string right)
    {
        var trimmedLeft = left.Trim();
        var trimmedRight = right.Trim();

        if (Guid.TryParse(trimmedLeft, out var leftGuid) && Guid.TryParse(trimmedRight, out var rightGuid))
        {
            return leftGuid == rightGuid;
        }

        return string.Equals(trimmedLeft, trimmedRight, StringComparison.Ordinal);
    }

    private static string? TryReadTenantIdFromBearerTokenPlaceholder(HttpContext context)
    {
        var authorization = context.Request.Headers.Authorization.FirstOrDefault();

        if (string.IsNullOrWhiteSpace(authorization)
            || !authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authorization["Bearer ".Length..].Trim();
        return TryReadTenantIdFromJwtToken(token);
    }

    private static string? TryReadTenantIdFromAccessTokenQueryPlaceholder(HttpContext context)
    {
        var token = context.Request.Query[AccessTokenQueryName].FirstOrDefault();
        return string.IsNullOrWhiteSpace(token)
            ? null
            : TryReadTenantIdFromJwtToken(token.Trim());
    }

    private static string? TryReadTenantIdFromJwtToken(string token)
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

            if (payload.RootElement.TryGetProperty(TenantClaimName, out var tenantClaim)
                && tenantClaim.ValueKind == JsonValueKind.String)
            {
                return tenantClaim.GetString();
            }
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

        return null;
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

    private static Task WriteTenantProblemAsync(HttpContext context, int statusCode, string detail)
    {
        context.Response.StatusCode = statusCode;

        return context.Response.WriteAsJsonAsync(new
        {
            type = "https://clinicsaas.local/problems/tenant-context",
            title = "Tenant context required",
            status = statusCode,
            detail
        });
    }
}
