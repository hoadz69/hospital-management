using ClinicSaaS.Contracts.Realtime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ClinicSaaS.BuildingBlocks.Realtime;

/// <summary>
/// Extension đăng ký <see cref="IRealtimeEventDispatcher"/> vào DI container cho các domain microservice.
/// </summary>
public static class RealtimeDispatcherServiceCollectionExtensions
{
    /// <summary>
    /// Đăng ký <see cref="HttpRealtimeEventDispatcher"/> nếu <c>REALTIME_GATEWAY_URL</c> hợp lệ, hoặc fallback về <see cref="NoOpRealtimeEventDispatcher"/>.
    /// </summary>
    /// <param name="services">Service collection của microservice.</param>
    /// <param name="configuration">Cấu hình runtime (đọc <c>REALTIME_GATEWAY_URL</c>, <c>InternalRealtime:ApiKey</c>, <c>REALTIME_INTERNAL_PUBLISH_KEY</c>).</param>
    /// <param name="environment">Thông tin môi trường chạy để xác định fallback dev key an toàn.</param>
    /// <returns>Service collection sau khi đăng ký realtime dispatcher.</returns>
    public static IServiceCollection AddRealtimeEventDispatcher(
        this IServiceCollection services,
        IConfiguration? configuration = null,
        IHostEnvironment? environment = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var rawBaseUrl = FirstConfiguredValue(
            configuration?["REALTIME_GATEWAY_URL"],
            configuration?["Services:RealtimeGateway"],
            configuration?["RealtimeGateway:BaseUrl"],
            Environment.GetEnvironmentVariable("REALTIME_GATEWAY_URL"));

        if (!TryNormalizeHttpBaseUri(rawBaseUrl, out var baseUri))
        {
            services.AddSingleton<IRealtimeEventDispatcher>(NoOpRealtimeEventDispatcher.Instance);
            return services;
        }

        var internalApiKey = ResolveInternalApiKey(configuration, environment);
        var timeout = TimeSpan.FromSeconds(2);

        services.Configure<RealtimeDispatcherOptions>(options =>
        {
            options.BaseUrl = baseUri!.ToString();
            options.InternalApiKey = internalApiKey;
            options.Timeout = timeout;
        });

        services.AddHttpClient(RealtimeDispatcherOptions.HttpClientName, client =>
        {
            client.BaseAddress = baseUri;
            client.Timeout = timeout;
        });

        services.AddSingleton<IRealtimeEventDispatcher, HttpRealtimeEventDispatcher>();
        return services;
    }

    private static string? ResolveInternalApiKey(IConfiguration? configuration, IHostEnvironment? environment)
    {
        var configuredKey = FirstConfiguredValue(
            configuration?["InternalRealtime:ApiKey"],
            configuration?["REALTIME_INTERNAL_PUBLISH_KEY"],
            configuration?["INTERNAL_REALTIME_KEY"],
            Environment.GetEnvironmentVariable("InternalRealtime__ApiKey"),
            Environment.GetEnvironmentVariable("REALTIME_INTERNAL_PUBLISH_KEY"),
            Environment.GetEnvironmentVariable("INTERNAL_REALTIME_KEY"));

        if (!string.IsNullOrWhiteSpace(configuredKey))
        {
            return configuredKey;
        }

        var isDevOrTest = environment is not null
            ? environment.IsDevelopment() || environment.IsEnvironment("Testing")
            : IsDevelopmentOrTestingEnvironmentVariable();

        return isDevOrTest ? RealtimeDispatcherOptions.DevDefaultInternalApiKey : null;
    }

    private static bool IsDevelopmentOrTestingEnvironmentVariable()
    {
        var envName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");

        return string.Equals(envName, Environments.Development, StringComparison.OrdinalIgnoreCase)
            || string.Equals(envName, "Testing", StringComparison.OrdinalIgnoreCase);
    }

    private static string? FirstConfiguredValue(params string?[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            var trimmed = candidate.Trim();
            if (trimmed.Contains("${", StringComparison.Ordinal)
                || trimmed.Contains('<', StringComparison.Ordinal)
                || trimmed.Contains('>', StringComparison.Ordinal))
            {
                continue;
            }

            return trimmed;
        }

        return null;
    }

    private static bool TryNormalizeHttpBaseUri(string? rawBaseUrl, out Uri? baseUri)
    {
        baseUri = null;
        if (string.IsNullOrWhiteSpace(rawBaseUrl))
        {
            return false;
        }

        if (!Uri.TryCreate(rawBaseUrl, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        if (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        baseUri = parsed;
        return true;
    }
}
