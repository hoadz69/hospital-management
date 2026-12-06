using ClinicSaaS.BuildingBlocks.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ClinicSaaS.BuildingBlocks.Authorization;

/// <summary>
/// Cấu hình xác thực chữ ký JWT HMAC-SHA256 và chính sách khóa header RBAC placeholder cho toàn bộ service.
/// </summary>
public sealed class ClinicJwtValidationOptions
{
    /// <summary>
    /// Tên section cấu hình chính (`JwtValidation`).
    /// </summary>
    public const string SectionName = OptionsSectionNames.JwtValidation;

    /// <summary>
    /// Tên section cấu hình fallback dùng chung khóa phát hành token từ Identity Service (`IdentityService:ClinicAdminJwt`).
    /// </summary>
    public const string IdentityJwtFallbackSectionName = "IdentityService:ClinicAdminJwt";

    /// <summary>
    /// Bật xác thực chữ ký HMAC-SHA256, `iss`, `aud`, `exp`/`nbf` cho Bearer và `?access_token=` JWT.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Issuer kỳ vọng khi validate JWT.
    /// </summary>
    public string? Issuer { get; set; }

    /// <summary>
    /// Audience kỳ vọng khi validate JWT.
    /// </summary>
    public string? Audience { get; set; }

    /// <summary>
    /// Symmetric signing key dùng để xác thực chữ ký HMAC-SHA256.
    /// </summary>
    public string? SigningKey { get; set; }

    /// <summary>
    /// Cho phép fallback sang header placeholder (`X-Clinic-Role` / `X-Owner-Role`) khi không ở môi trường Production.
    /// </summary>
    public bool AllowPlaceholderHeaderFallback { get; set; } = true;

    /// <summary>
    /// Kiểm tra cấu hình có đủ SigningKey để thực hiện xác thực chữ ký JWT hay không.
    /// </summary>
    public bool HasSigningKey() => !string.IsNullOrWhiteSpace(SigningKey);
}

/// <summary>
/// Helper đọc cấu hình <see cref="ClinicJwtValidationOptions"/> nhất quán giữa DI, middleware và endpoint filters.
/// </summary>
public static class ClinicJwtValidationPolicy
{
    /// <summary>
    /// Resolve <see cref="ClinicJwtValidationOptions"/> từ <see cref="IServiceProvider"/> (ưu tiên options đã cấu hình, fallback sang <see cref="IConfiguration"/> và <see cref="IHostEnvironment"/>).
    /// </summary>
    /// <param name="serviceProvider">Service provider của request hoặc host.</param>
    /// <returns>Bản ghi options đã chuẩn hóa theo môi trường hiện tại.</returns>
    public static ClinicJwtValidationOptions Resolve(IServiceProvider? serviceProvider)
    {
        if (serviceProvider is null)
        {
            return new ClinicJwtValidationOptions();
        }

        var environment = serviceProvider.GetService<IHostEnvironment>();
        var configuration = serviceProvider.GetService<IConfiguration>();

        var hasConfiguredOptions =
            serviceProvider.GetServices<IConfigureOptions<ClinicJwtValidationOptions>>().Any()
            || serviceProvider.GetServices<IPostConfigureOptions<ClinicJwtValidationOptions>>().Any();

        if (hasConfiguredOptions)
        {
            var configured = serviceProvider.GetService<IOptions<ClinicJwtValidationOptions>>()?.Value;
            if (configured is not null)
            {
                return NormalizeWithConfigurationAndEnvironment(configured, configuration, environment);
            }
        }

        return FromConfiguration(configuration, environment);
    }

    /// <summary>
    /// Resolve <see cref="ClinicJwtValidationOptions"/> từ <see cref="HttpContext"/> hiện tại.
    /// </summary>
    public static ClinicJwtValidationOptions Resolve(HttpContext? httpContext)
    {
        return Resolve(httpContext?.RequestServices);
    }

    /// <summary>
    /// Tạo <see cref="ClinicJwtValidationOptions"/> từ <see cref="IConfiguration"/> với fallback sang `IdentityService:ClinicAdminJwt` và môi trường.
    /// </summary>
    public static ClinicJwtValidationOptions FromConfiguration(
        IConfiguration? configuration,
        IHostEnvironment? environment = null)
    {
        if (configuration is null)
        {
            return new ClinicJwtValidationOptions
            {
                AllowPlaceholderHeaderFallback = !(environment?.IsProduction() ?? false)
            };
        }

        var jwtSection = configuration.GetSection(ClinicJwtValidationOptions.SectionName);
        var identitySection = configuration.GetSection(ClinicJwtValidationOptions.IdentityJwtFallbackSectionName);

        var enabled = jwtSection.GetValue<bool?>("Enabled") ?? false;
        var issuer = FirstNonWhiteSpace(jwtSection["Issuer"], identitySection["Issuer"]);
        var audience = FirstNonWhiteSpace(jwtSection["Audience"], identitySection["Audience"]);
        var signingKey = FirstNonWhiteSpace(jwtSection["SigningKey"], identitySection["SigningKey"]);
        var allowPlaceholderFallback = environment?.IsProduction() == true
            ? false
            : jwtSection.GetValue<bool?>("AllowPlaceholderHeaderFallback") ?? true;

        return new ClinicJwtValidationOptions
        {
            Enabled = enabled,
            Issuer = issuer,
            Audience = audience,
            SigningKey = signingKey,
            AllowPlaceholderHeaderFallback = allowPlaceholderFallback
        };
    }

    /// <summary>
    /// Cho biết request hiện tại có được phép fallback sang `X-Clinic-Role` / `X-Owner-Role` hay không.
    /// Luôn trả về `false` khi `IHostEnvironment.IsProduction()` là `true` hoặc `AllowPlaceholderHeaderFallback == false`.
    /// </summary>
    public static bool IsPlaceholderHeaderFallbackAllowed(HttpContext? httpContext)
    {
        if (httpContext is null)
        {
            return true;
        }

        var environment = httpContext.RequestServices?.GetService<IHostEnvironment>();
        if (environment?.IsProduction() == true)
        {
            return false;
        }

        var options = Resolve(httpContext);
        return options.AllowPlaceholderHeaderFallback;
    }

    private static ClinicJwtValidationOptions NormalizeWithConfigurationAndEnvironment(
        ClinicJwtValidationOptions configured,
        IConfiguration? configuration,
        IHostEnvironment? environment)
    {
        var identitySection = configuration?.GetSection(ClinicJwtValidationOptions.IdentityJwtFallbackSectionName);
        var issuer = FirstNonWhiteSpace(configured.Issuer, identitySection?["Issuer"]);
        var audience = FirstNonWhiteSpace(configured.Audience, identitySection?["Audience"]);
        var signingKey = FirstNonWhiteSpace(configured.SigningKey, identitySection?["SigningKey"]);
        var allowPlaceholder = environment?.IsProduction() == true
            ? false
            : configured.AllowPlaceholderHeaderFallback;

        return new ClinicJwtValidationOptions
        {
            Enabled = configured.Enabled,
            Issuer = issuer,
            Audience = audience,
            SigningKey = signingKey,
            AllowPlaceholderHeaderFallback = allowPlaceholder
        };
    }

    private static string? FirstNonWhiteSpace(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return null;
    }
}
