using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ClinicSaaS.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.Tokens;

namespace ClinicSaaS.BuildingBlocks.Authorization;

/// <summary>
/// Kết quả xác thực chữ ký và claims JWT từ `Authorization: Bearer` hoặc hub `?access_token=`.
/// </summary>
public sealed record JwtValidationOutcome(
    bool IsValid,
    bool HasToken,
    ClaimsPrincipal? BearerPrincipal,
    ClaimsPrincipal? HubAccessTokenPrincipal,
    string? FailureReason)
{
    public ClaimsPrincipal? PrimaryPrincipal => BearerPrincipal ?? HubAccessTokenPrincipal;

    public static JwtValidationOutcome NoToken { get; } = new(true, false, null, null, null);

    public static JwtValidationOutcome Valid(
        ClaimsPrincipal? bearerPrincipal,
        ClaimsPrincipal? hubAccessTokenPrincipal) =>
        new(true, bearerPrincipal is not null || hubAccessTokenPrincipal is not null, bearerPrincipal, hubAccessTokenPrincipal, null);

    public static JwtValidationOutcome Invalid(string failureReason) =>
        new(false, true, null, null, failureReason);
}

/// <summary>
/// Bộ xác thực JWT HMAC-SHA256 dùng chung cho `TenantContextMiddleware` và `AuthRbacPlaceholderMiddleware`.
/// </summary>
public static class ClinicJwtTokenValidator
{
    /// <summary>
    /// Key lưu kết quả xác thực JWT trong `HttpContext.Items` để tránh validate lặp giữa các middleware.
    /// </summary>
    public const string ValidationOutcomeItemKey = "ClinicSaaS.JwtValidationOutcome";

    private static readonly string[] AllowedAlgorithms = [SecurityAlgorithms.HmacSha256];

    /// <summary>
    /// Kiểm tra xem request hiện tại có mang Bearer token hoặc hub `?access_token=` hay không.
    /// </summary>
    public static bool TryExtractBearerToken(HttpContext context, out string? token)
    {
        var authorization = context.Request.Headers.Authorization.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authorization)
            || !authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            token = null;
            return false;
        }

        token = authorization["Bearer ".Length..].Trim();
        return true;
    }

    /// <summary>
    /// Kiểm tra xem hub request (`/hubs*`) có mang query `?access_token=` hay không.
    /// </summary>
    public static bool TryExtractHubAccessToken(HttpContext context, out string? token)
    {
        if (!context.Request.Path.StartsWithSegments(TenantContextMiddleware.HubPathPrefix, StringComparison.OrdinalIgnoreCase))
        {
            token = null;
            return false;
        }

        if (!context.Request.Query.TryGetValue(TenantContextMiddleware.AccessTokenQueryName, out var values))
        {
            token = null;
            return false;
        }

        token = values.FirstOrDefault()?.Trim();
        return true;
    }

    /// <summary>
    /// Xác thực toàn bộ token có trên `HttpContext` (Bearer và/hoặc `/hubs* ?access_token=`) khi `JwtValidation:Enabled` bật.
    /// </summary>
    public static JwtValidationOutcome ValidateRequestTokens(
        HttpContext context,
        ClinicJwtValidationOptions options)
    {
        if (context.Items.TryGetValue(ValidationOutcomeItemKey, out var cached)
            && cached is JwtValidationOutcome cachedOutcome)
        {
            return cachedOutcome;
        }

        var hasBearer = TryExtractBearerToken(context, out var bearerToken);
        var hasHubToken = TryExtractHubAccessToken(context, out var hubToken);

        if (!hasBearer && !hasHubToken)
        {
            return JwtValidationOutcome.NoToken;
        }

        if (!options.HasSigningKey())
        {
            var missingKeyOutcome = JwtValidationOutcome.Invalid(
                "JWT signing key is not configured while cryptographic JWT validation is enabled.");
            context.Items[ValidationOutcomeItemKey] = missingKeyOutcome;
            return missingKeyOutcome;
        }

        ClaimsPrincipal? bearerPrincipal = null;
        if (hasBearer)
        {
            if (string.IsNullOrWhiteSpace(bearerToken))
            {
                var emptyOutcome = JwtValidationOutcome.Invalid("Bearer token is empty.");
                context.Items[ValidationOutcomeItemKey] = emptyOutcome;
                return emptyOutcome;
            }

            if (!TryValidateToken(bearerToken, options, out bearerPrincipal, out var bearerFailure))
            {
                var failedOutcome = JwtValidationOutcome.Invalid(bearerFailure!);
                context.Items[ValidationOutcomeItemKey] = failedOutcome;
                return failedOutcome;
            }
        }

        ClaimsPrincipal? hubPrincipal = null;
        if (hasHubToken)
        {
            if (string.IsNullOrWhiteSpace(hubToken))
            {
                var emptyHubOutcome = JwtValidationOutcome.Invalid("Hub access_token query parameter is empty.");
                context.Items[ValidationOutcomeItemKey] = emptyHubOutcome;
                return emptyHubOutcome;
            }

            if (!TryValidateToken(hubToken, options, out hubPrincipal, out var hubFailure))
            {
                var failedOutcome = JwtValidationOutcome.Invalid(hubFailure!);
                context.Items[ValidationOutcomeItemKey] = failedOutcome;
                return failedOutcome;
            }
        }

        var successOutcome = JwtValidationOutcome.Valid(bearerPrincipal, hubPrincipal);
        context.Items[ValidationOutcomeItemKey] = successOutcome;

        if (context.User.Identity?.IsAuthenticated != true && successOutcome.PrimaryPrincipal is not null)
        {
            context.User = successOutcome.PrimaryPrincipal;
        }

        return successOutcome;
    }

    /// <summary>
    /// Xác thực chữ ký HMAC-SHA256, Issuer, Audience và Lifetime của một chuỗi JWT bằng `JwtSecurityTokenHandler.ValidateToken`.
    /// </summary>
    public static bool TryValidateToken(
        string token,
        ClinicJwtValidationOptions options,
        out ClaimsPrincipal? principal,
        out string? failureReason)
    {
        principal = null;
        failureReason = null;

        if (string.IsNullOrWhiteSpace(token))
        {
            failureReason = "JWT token is empty.";
            return false;
        }

        if (!options.HasSigningKey())
        {
            failureReason = "JWT signing key is not configured.";
            return false;
        }

        var handler = new JwtSecurityTokenHandler
        {
            MapInboundClaims = false
        };

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey!.Trim())),
            RequireSignedTokens = true,
            ValidAlgorithms = AllowedAlgorithms,
            ValidateIssuer = !string.IsNullOrWhiteSpace(options.Issuer),
            ValidIssuer = options.Issuer?.Trim(),
            ValidateAudience = !string.IsNullOrWhiteSpace(options.Audience),
            ValidAudience = options.Audience?.Trim(),
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.Zero
        };

        try
        {
            principal = handler.ValidateToken(token, validationParameters, out _);
            return true;
        }
        catch (SecurityTokenExpiredException)
        {
            failureReason = "JWT token has expired.";
            return false;
        }
        catch (SecurityTokenNotYetValidException)
        {
            failureReason = "JWT token is not yet valid.";
            return false;
        }
        catch (SecurityTokenInvalidSignatureException)
        {
            failureReason = "JWT token signature is invalid.";
            return false;
        }
        catch (SecurityTokenInvalidIssuerException)
        {
            failureReason = "JWT token issuer is invalid.";
            return false;
        }
        catch (SecurityTokenInvalidAudienceException)
        {
            failureReason = "JWT token audience is invalid.";
            return false;
        }
        catch (SecurityTokenException)
        {
            failureReason = "JWT token failed security validation.";
            return false;
        }
        catch (ArgumentException)
        {
            failureReason = "JWT token is malformed.";
            return false;
        }
    }

    /// <summary>
    /// Trả lỗi HTTP 401 Unauthorized dạng ProblemDetails khi JWT không hợp lệ.
    /// </summary>
    public static Task WriteUnauthorizedProblemAsync(HttpContext context, string detail)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return context.Response.WriteAsJsonAsync(new
        {
            type = "https://clinicsaas.local/problems/invalid-token",
            title = "Authentication failed",
            status = StatusCodes.Status401Unauthorized,
            detail
        });
    }
}
