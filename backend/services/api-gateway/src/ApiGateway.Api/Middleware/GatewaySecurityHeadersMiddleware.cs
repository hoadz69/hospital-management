using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace ApiGateway.Api.Middleware;

/// <summary>
/// Tùy chọn cấu hình security headers cho mọi phản hồi HTTP từ API Gateway.
/// </summary>
public sealed class GatewaySecurityHeadersOptions
{
    public const string DefaultContentTypeOptions = "nosniff";
    public const string DefaultReferrerPolicy = "strict-origin-when-cross-origin";
    public const string DefaultPermissionsPolicy = "camera=(), microphone=(), geolocation=()";

    /// <summary>
    /// Giá trị header <c>X-Content-Type-Options</c>.
    /// </summary>
    public string ContentTypeOptions { get; init; } = DefaultContentTypeOptions;

    /// <summary>
    /// Giá trị header <c>Referrer-Policy</c>.
    /// </summary>
    public string ReferrerPolicy { get; init; } = DefaultReferrerPolicy;

    /// <summary>
    /// Giá trị header <c>X-Frame-Options</c> (mặc định <c>SAMEORIGIN</c> ở Development, <c>DENY</c> ở Production).
    /// </summary>
    public string FrameOptions { get; init; } = "DENY";

    /// <summary>
    /// Giá trị header <c>Permissions-Policy</c>.
    /// </summary>
    public string PermissionsPolicy { get; init; } = DefaultPermissionsPolicy;

    /// <summary>
    /// Khởi tạo <see cref="GatewaySecurityHeadersOptions"/> từ cấu hình và môi trường thực thi.
    /// </summary>
    /// <param name="configuration">Cấu hình ứng dụng.</param>
    /// <param name="environment">Môi trường host hiện tại.</param>
    /// <returns>Instance tùy chọn security headers đã chuẩn hóa.</returns>
    public static GatewaySecurityHeadersOptions FromConfiguration(
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        var configuredFrameOptions = configuration["SecurityHeaders:FrameOptions"];
        var frameOptions = !string.IsNullOrWhiteSpace(configuredFrameOptions)
            ? configuredFrameOptions.Trim()
            : (environment.IsDevelopment() ? "SAMEORIGIN" : "DENY");

        var configuredPermissionsPolicy = configuration["SecurityHeaders:PermissionsPolicy"];
        var permissionsPolicy = !string.IsNullOrWhiteSpace(configuredPermissionsPolicy)
            ? configuredPermissionsPolicy.Trim()
            : DefaultPermissionsPolicy;

        return new GatewaySecurityHeadersOptions
        {
            ContentTypeOptions = DefaultContentTypeOptions,
            ReferrerPolicy = DefaultReferrerPolicy,
            FrameOptions = frameOptions,
            PermissionsPolicy = permissionsPolicy
        };
    }
}

/// <summary>
/// Middleware gắn các HTTP security headers chuẩn vào mọi response đi qua API Gateway.
/// </summary>
/// <param name="next">Middleware kế tiếp trong pipeline.</param>
/// <param name="options">Tùy chọn security headers đã cấu hình.</param>
public sealed class GatewaySecurityHeadersMiddleware(
    RequestDelegate next,
    GatewaySecurityHeadersOptions options)
{
    private readonly RequestDelegate _next = next ?? throw new ArgumentNullException(nameof(next));
    private readonly GatewaySecurityHeadersOptions _options = options ?? throw new ArgumentNullException(nameof(options));

    /// <summary>
    /// Gắn security headers lên response và chuyển tiếp request sang middleware kế tiếp.
    /// </summary>
    /// <param name="context">Ngữ cảnh HTTP hiện tại.</param>
    /// <returns>Task hoàn tất sau khi pipeline phía sau xử lý xong.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = _options.ContentTypeOptions;
        headers["Referrer-Policy"] = _options.ReferrerPolicy;
        headers["X-Frame-Options"] = _options.FrameOptions;
        headers["Permissions-Policy"] = _options.PermissionsPolicy;

        await _next(context);
    }
}
