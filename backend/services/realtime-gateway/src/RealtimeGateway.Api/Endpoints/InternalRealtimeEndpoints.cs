using System.Security.Cryptography;
using System.Text;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Realtime;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Mvc;
using RealtimeGateway.Application.Realtime;
using RealtimeGateway.Domain.Events;

namespace RealtimeGateway.Api.Endpoints;

/// <summary>
/// Endpoint nội bộ tiếp nhận sự kiện realtime từ các domain microservice và fan-out tới tenant group trên SignalR.
/// </summary>
public static class InternalRealtimeEndpoints
{
    /// <summary>
    /// Đường dẫn HTTP POST nội bộ dùng để phát sự kiện realtime từ domain services.
    /// </summary>
    public const string PublishRoute = "/api/internal/realtime/publish";

    /// <summary>
    /// Tên header chứa khóa xác thực nội bộ giữa các microservice và Realtime Gateway.
    /// </summary>
    public const string InternalApiKeyHeaderName = "X-Internal-Realtime-Key";

    /// <summary>
    /// Khóa mặc định chỉ áp dụng cho môi trường Development/Testing khi chưa cấu hình key riêng.
    /// </summary>
    public const string DevDefaultInternalApiKey = "dev-internal-realtime-key";

    /// <summary>
    /// Đăng ký endpoint <c>POST /api/internal/realtime/publish</c> miễn tenant header và bảo vệ bằng khóa nội bộ.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của Realtime Gateway.</param>
    /// <returns>Chính <see cref="IEndpointRouteBuilder"/> đã truyền vào để tiếp tục chain cấu hình.</returns>
    public static IEndpointRouteBuilder MapInternalRealtimeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapPost(PublishRoute, async (
            [FromBody] PublishRealtimeEventRequest? request,
            HttpContext httpContext,
            IConfiguration configuration,
            IHostEnvironment environment,
            IClinicRealtimePublisher publisher,
            CancellationToken cancellationToken) =>
        {
            var expectedKey = ResolveExpectedInternalKey(configuration, environment);
            if (string.IsNullOrWhiteSpace(expectedKey))
            {
                return Results.Problem(
                    detail: "Internal realtime publish API key is not configured.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Internal realtime authorization failed");
            }

            var providedKey = httpContext.Request.Headers[InternalApiKeyHeaderName].FirstOrDefault()?.Trim();
            if (!IsValidApiKey(providedKey, expectedKey))
            {
                return Results.Problem(
                    detail: $"Missing or invalid {InternalApiKeyHeaderName} header.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Internal realtime authorization failed");
            }

            var validationErrors = ValidatePublishRequest(request);
            if (validationErrors.Count > 0)
            {
                return Results.ValidationProblem(validationErrors);
            }

            var headerCorrelationId = httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName].FirstOrDefault();
            var correlationId = !string.IsNullOrWhiteSpace(request!.CorrelationId)
                ? request.CorrelationId
                : headerCorrelationId;

            var envelope = ClinicRealtimeEnvelope.Create(
                request.TenantId,
                request.EventName,
                request.Payload,
                correlationId,
                request.OccurredAtUtc);

            var tenantGroup = await publisher.PublishAsync(envelope, cancellationToken);

            return Results.Ok(new PublishRealtimeEventResponse(
                envelope.EventId,
                envelope.TenantId,
                envelope.EventName,
                tenantGroup,
                envelope.OccurredAtUtc,
                envelope.CorrelationId));
        })
            .AllowPlatformScope()
            .AllowAnonymous()
            .WithTags("Internal Realtime")
            .WithName("PublishInternalRealtimeEvent")
            .WithSummary("Internal endpoint to fan-out domain realtime events to tenant SignalR groups.");

        return endpoints;
    }

    private static Dictionary<string, string[]> ValidatePublishRequest(PublishRealtimeEventRequest? request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (request is null)
        {
            errors["request"] = ["Request body is required."];
            return errors;
        }

        if (request.TenantId == Guid.Empty)
        {
            errors["tenantId"] = ["TenantId must be a non-empty GUID."];
        }

        if (string.IsNullOrWhiteSpace(request.EventName))
        {
            errors["eventName"] = ["EventName is required."];
        }
        else if (!Domain.Events.ClinicRealtimeEventNames.IsSupported(request.EventName))
        {
            errors["eventName"] = [$"Realtime event '{request.EventName}' is not supported."];
        }

        return errors;
    }

    internal static string? ResolveExpectedInternalKey(IConfiguration configuration, IHostEnvironment environment)
    {
        string?[] candidates =
        [
            configuration["InternalRealtime:ApiKey"],
            configuration["REALTIME_INTERNAL_PUBLISH_KEY"],
            configuration["INTERNAL_REALTIME_KEY"],
            Environment.GetEnvironmentVariable("InternalRealtime__ApiKey"),
            Environment.GetEnvironmentVariable("REALTIME_INTERNAL_PUBLISH_KEY"),
            Environment.GetEnvironmentVariable("INTERNAL_REALTIME_KEY")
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

        return environment.IsDevelopment() || environment.IsEnvironment("Testing")
            ? DevDefaultInternalApiKey
            : null;
    }

    private static bool IsValidApiKey(string? providedKey, string expectedKey)
    {
        if (string.IsNullOrWhiteSpace(providedKey))
        {
            return false;
        }

        var providedBytes = Encoding.UTF8.GetBytes(providedKey);
        var expectedBytes = Encoding.UTF8.GetBytes(expectedKey);
        return providedBytes.Length == expectedBytes.Length
            && CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
    }
}
