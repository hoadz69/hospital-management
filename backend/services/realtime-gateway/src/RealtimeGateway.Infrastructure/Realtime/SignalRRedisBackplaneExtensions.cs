using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using StackExchange.Redis;

namespace RealtimeGateway.Infrastructure.Realtime;

/// <summary>
/// Extension cấu hình SignalR Redis Backplane khi có <c>REDIS_CONNECTION_STRING</c> hợp lệ và không ở môi trường Testing.
/// </summary>
public static class SignalRRedisBackplaneExtensions
{
    private const string ChannelPrefix = "clinicsaas-realtime";

    /// <summary>
    /// Kích hoạt StackExchange.Redis SignalR backplane nếu có chuỗi kết nối Redis và môi trường khác <c>Testing</c>.
    /// </summary>
    /// <param name="signalRBuilder">SignalR server builder của ứng dụng.</param>
    /// <param name="configuration">Cấu hình runtime chứa <c>REDIS_CONNECTION_STRING</c>, <c>ConnectionStrings:Redis</c> hoặc <c>Redis:ConnectionString</c>.</param>
    /// <param name="environment">Môi trường host hiện tại; bỏ qua Redis khi là <c>Testing</c>.</param>
    /// <returns>Chính <see cref="ISignalRServerBuilder"/> để tiếp tục chain cấu hình.</returns>
    public static ISignalRServerBuilder AddClinicRedisBackplaneIfConfigured(
        this ISignalRServerBuilder signalRBuilder,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(signalRBuilder);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        var connectionString = ResolveRedisConnectionString(configuration);
        if (string.IsNullOrWhiteSpace(connectionString) || environment.IsEnvironment("Testing"))
        {
            return signalRBuilder;
        }

        var redisConfig = ParseRedisConfiguration(connectionString);
        redisConfig.ChannelPrefix = RedisChannel.Literal(ChannelPrefix);

        signalRBuilder.AddStackExchangeRedis(options =>
        {
            options.Configuration = redisConfig;
        });

        return signalRBuilder;
    }

    /// <summary>
    /// Kiểm tra điều kiện bật Redis backplane theo cấu hình và môi trường hiện tại.
    /// </summary>
    /// <param name="configuration">Cấu hình runtime cần kiểm tra.</param>
    /// <param name="environment">Môi trường host hiện tại.</param>
    /// <returns>True nếu Redis backplane sẽ được cấu hình; ngược lại là false.</returns>
    public static bool ShouldEnableRedisBackplane(IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        return !environment.IsEnvironment("Testing")
            && !string.IsNullOrWhiteSpace(ResolveRedisConnectionString(configuration));
    }

    /// <summary>
    /// Đọc chuỗi kết nối Redis theo thứ tự ưu tiên <c>REDIS_CONNECTION_STRING</c>, <c>ConnectionStrings:Redis</c>, <c>Redis:ConnectionString</c>.
    /// </summary>
    /// <param name="configuration">Cấu hình runtime.</param>
    /// <returns>Chuỗi kết nối hợp lệ hoặc null nếu chưa cấu hình.</returns>
    public static string? ResolveRedisConnectionString(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        string?[] candidates =
        [
            configuration["REDIS_CONNECTION_STRING"],
            configuration.GetConnectionString("Redis"),
            configuration["Redis:ConnectionString"],
            Environment.GetEnvironmentVariable("REDIS_CONNECTION_STRING")
        ];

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

    /// <summary>
    /// Phân tích chuỗi kết nối Redis dạng <c>host:port</c> hoặc URI <c>redis://</c>/<c>rediss://</c> sang <see cref="ConfigurationOptions"/>.
    /// </summary>
    /// <param name="rawConnectionString">Chuỗi kết nối Redis đầu vào.</param>
    /// <returns>Đối tượng <see cref="ConfigurationOptions"/> đã chuẩn hóa.</returns>
    public static ConfigurationOptions ParseRedisConfiguration(string rawConnectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawConnectionString);

        var trimmed = rawConnectionString.Trim();
        if ((trimmed.StartsWith("redis://", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("rediss://", StringComparison.OrdinalIgnoreCase))
            && Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            var options = new ConfigurationOptions
            {
                Ssl = string.Equals(uri.Scheme, "rediss", StringComparison.OrdinalIgnoreCase),
                AbortOnConnectFail = false
            };

            var port = uri.IsDefaultPort || uri.Port <= 0 ? 6379 : uri.Port;
            options.EndPoints.Add(uri.Host, port);

            if (!string.IsNullOrWhiteSpace(uri.UserInfo))
            {
                var separator = uri.UserInfo.IndexOf(':');
                if (separator >= 0)
                {
                    var user = Uri.UnescapeDataString(uri.UserInfo[..separator]);
                    var password = Uri.UnescapeDataString(uri.UserInfo[(separator + 1)..]);
                    if (!string.IsNullOrWhiteSpace(user))
                    {
                        options.User = user;
                    }

                    if (!string.IsNullOrWhiteSpace(password))
                    {
                        options.Password = password;
                    }
                }
                else
                {
                    options.Password = Uri.UnescapeDataString(uri.UserInfo);
                }
            }

            if (uri.AbsolutePath.Length > 1
                && int.TryParse(uri.AbsolutePath.Trim('/'), out var dbIndex)
                && dbIndex >= 0)
            {
                options.DefaultDatabase = dbIndex;
            }

            return options;
        }

        var parsed = ConfigurationOptions.Parse(trimmed);
        parsed.AbortOnConnectFail = false;
        return parsed;
    }
}
