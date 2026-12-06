using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ApiGateway.Api.Security;

/// <summary>
/// Cấu hình và phân giải policy Rate Limiting cho API Gateway theo IP khách và nhóm route.
/// </summary>
public static class GatewayRateLimitingExtensions
{
    /// <summary>
    /// Tên policy giới hạn chặt cho các route xác thực (<c>/api/identity/*</c>, <c>/api/public/tenants/*/auth/*</c>).
    /// </summary>
    public const string AuthStrictPolicyName = "auth-strict";

    /// <summary>
    /// Tên policy mặc định cho các route API thông thường (<c>/api/*</c>).
    /// </summary>
    public const string ApiDefaultPolicyName = "api-default";

    /// <summary>
    /// Ngưỡng mặc định cho <see cref="AuthStrictPolicyName"/> (requests/window).
    /// </summary>
    public const int DefaultAuthPermitLimit = 30;

    /// <summary>
    /// Ngưỡng mặc định cho <see cref="ApiDefaultPolicyName"/> (requests/window).
    /// </summary>
    public const int DefaultApiPermitLimit = 240;

    /// <summary>
    /// Thời lượng cửa sổ mặc định (giây).
    /// </summary>
    public const int DefaultWindowSeconds = 60;

    /// <summary>
    /// Đăng ký ASP.NET Core Rate Limiter dùng <see cref="FixedWindowRateLimiter"/> phân vùng theo IP và policy route.
    /// </summary>
    /// <param name="services">Service collection của API Gateway.</param>
    /// <param name="configuration">Cấu hình ứng dụng.</param>
    /// <param name="environment">Môi trường host hiện tại.</param>
    /// <returns>Service collection sau khi đăng ký rate limiter.</returns>
    public static IServiceCollection AddGatewayRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        var enabledOverride = configuration.GetValue<bool?>("RateLimiting:Enabled");
        var isEnabled = enabledOverride ?? !environment.IsEnvironment("Testing");

        var authPermitLimit = Math.Max(
            1,
            configuration.GetValue<int?>("RateLimiting:AuthPermitLimit") ?? DefaultAuthPermitLimit);
        var apiPermitLimit = Math.Max(
            1,
            configuration.GetValue<int?>("RateLimiting:ApiPermitLimit") ?? DefaultApiPermitLimit);
        var windowSeconds = Math.Max(
            1,
            configuration.GetValue<int?>("RateLimiting:WindowSeconds") ?? DefaultWindowSeconds);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (rejectedContext, cancellationToken) =>
            {
                var retryAfterSeconds = windowSeconds;
                if (rejectedContext.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
                }

                rejectedContext.HttpContext.Response.Headers.RetryAfter =
                    retryAfterSeconds.ToString(CultureInfo.InvariantCulture);

                if (!rejectedContext.HttpContext.Response.HasStarted)
                {
                    rejectedContext.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    await rejectedContext.HttpContext.Response.WriteAsJsonAsync(new
                    {
                        type = "https://httpstatuses.com/429",
                        title = "Too Many Requests",
                        status = StatusCodes.Status429TooManyRequests,
                        detail = "Rate limit exceeded. Please retry later."
                    }, cancellationToken);
                }
            };

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                if (!isEnabled)
                {
                    return RateLimitPartition.GetNoLimiter("disabled");
                }

                var policyName = ResolveRateLimitPolicy(httpContext.Request.Path);
                if (policyName is null)
                {
                    return RateLimitPartition.GetNoLimiter("non-api");
                }

                var clientIp = ResolveClientIp(httpContext);
                var permitLimit = string.Equals(policyName, AuthStrictPolicyName, StringComparison.Ordinal)
                    ? authPermitLimit
                    : apiPermitLimit;

                var partitionKey = $"{policyName}:{clientIp}";
                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = permitLimit,
                        Window = TimeSpan.FromSeconds(windowSeconds),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0,
                        AutoReplenishment = true
                    });
            });
        });

        return services;
    }

    /// <summary>
    /// Xác định tên policy rate limiting áp dụng cho đường dẫn request hiện tại, hoặc <c>null</c> nếu không thuộc <c>/api/*</c>.
    /// </summary>
    /// <param name="path">Đường dẫn HTTP request.</param>
    /// <returns><see cref="AuthStrictPolicyName"/>, <see cref="ApiDefaultPolicyName"/> hoặc <c>null</c>.</returns>
    public static string? ResolveRateLimitPolicy(PathString path)
    {
        if (!path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (path.StartsWithSegments("/api/identity", StringComparison.OrdinalIgnoreCase))
        {
            return AuthStrictPolicyName;
        }

        if (path.StartsWithSegments("/api/public/tenants", StringComparison.OrdinalIgnoreCase, out var remaining))
        {
            var segments = remaining.Value?
                .Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments is { Length: >= 2 }
                && string.Equals(segments[1], "auth", StringComparison.OrdinalIgnoreCase))
            {
                return AuthStrictPolicyName;
            }
        }

        return ApiDefaultPolicyName;
    }

    /// <summary>
    /// Trích xuất IP khách hàng từ <c>X-Forwarded-For</c> (hop đầu tiên) hoặc <see cref="ConnectionInfo.RemoteIpAddress"/>.
    /// </summary>
    /// <param name="httpContext">Ngữ cảnh HTTP hiện tại.</param>
    /// <returns>Chuỗi định danh IP khách hàng dùng làm khóa phân vùng.</returns>
    public static string ResolveClientIp(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        var forwardedFor = httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwardedFor))
        {
            var firstHop = forwardedFor
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(firstHop))
            {
                return IPAddress.TryParse(firstHop, out var parsedIp)
                    ? parsedIp.ToString()
                    : firstHop;
            }
        }

        return httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
