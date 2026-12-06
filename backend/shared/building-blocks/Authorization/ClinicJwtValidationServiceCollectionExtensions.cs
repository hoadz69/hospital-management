using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ClinicSaaS.BuildingBlocks.Authorization;

/// <summary>
/// Extension đăng ký <see cref="ClinicJwtValidationOptions"/> từ section `JwtValidation` với fallback sang `IdentityService:ClinicAdminJwt`.
/// </summary>
public static class ClinicJwtValidationServiceCollectionExtensions
{
    /// <summary>
    /// Bind cấu hình xác thực JWT HMAC-SHA256 và khóa header placeholder dùng chung cho service.
    /// </summary>
    /// <param name="services">Service collection của ASP.NET Core host.</param>
    /// <param name="configuration">Configuration của ứng dụng.</param>
    /// <param name="environment">Host environment tùy chọn để cưỡng chế khóa header trong Production.</param>
    /// <returns>Service collection sau khi đăng ký options.</returns>
    public static IServiceCollection AddClinicJwtValidation(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment? environment = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<ClinicJwtValidationOptions>()
            .Configure<IServiceProvider>((options, serviceProvider) =>
            {
                var resolvedEnvironment = environment ?? serviceProvider.GetService<IHostEnvironment>();
                var bound = ClinicJwtValidationPolicy.FromConfiguration(configuration, resolvedEnvironment);
                options.Enabled = bound.Enabled;
                options.Issuer = bound.Issuer;
                options.Audience = bound.Audience;
                options.SigningKey = bound.SigningKey;
                options.AllowPlaceholderHeaderFallback = bound.AllowPlaceholderHeaderFallback;
            });

        return services;
    }
}
