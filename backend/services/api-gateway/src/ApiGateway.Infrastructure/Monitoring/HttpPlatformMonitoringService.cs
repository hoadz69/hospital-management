using System.Diagnostics;
using ApiGateway.Application.Monitoring;
using ClinicSaaS.Contracts.Monitoring;
using Microsoft.Extensions.Configuration;

namespace ApiGateway.Infrastructure.Monitoring;

/// <summary>
/// Dịch vụ thăm dò đồng thời endpoint `/health` của toàn bộ microservices downstream qua HTTP để tổng hợp cho Owner Admin.
/// </summary>
public sealed class HttpPlatformMonitoringService : IPlatformMonitoringService
{
    /// <summary>
    /// Tên named HttpClient dùng riêng cho thao tác probe `/health` với timeout giới hạn 2 giây.
    /// </summary>
    public const string ProbeHttpClientName = "MonitoringHealthProbe";

    private const int DegradedLatencyThresholdMs = 500;
    private static readonly TimeSpan PerProbeTimeout = TimeSpan.FromSeconds(2);

    private static readonly ServiceProbeDescriptor[] DownstreamRegistry =
    [
        new("realtime-gateway", "realtime-gateway", "Realtime Gateway", "gateway", "Cổng & Realtime", ".NET 9", 5035, "Services:RealtimeGateway", "REALTIME_GATEWAY_URL"),
        new("identity-service", "identity-service", "Identity Service", "core", "Nền tảng lõi", ".NET 9", 5283, "Services:IdentityService", "IDENTITY_SERVICE_URL"),
        new("tenant-service", "tenant-service", "Tenant Service", "core", "Nền tảng lõi", ".NET 9", 5006, "Services:TenantService", "CLINICSAAS_TENANT_SERVICE_BASE_URL"),
        new("domain-service", "domain-service", "Domain Service", "core", "Nền tảng lõi", ".NET 9", 5020, "Services:DomainService", "DOMAIN_SERVICE_URL"),
        new("website-cms-service", "website-cms-service", "Website CMS Service", "core", "Nền tảng lõi", ".NET 9", 5010, "Services:WebsiteCmsService", "CLINICSAAS_WEBSITE_CMS_SERVICE_BASE_URL"),
        new("template-service", "template-service", "Template Service", "core", "Nền tảng lõi", ".NET 9", 5011, "Services:TemplateService", "TEMPLATE_SERVICE_URL"),
        new("catalog-service", "catalog-service", "Catalog Service", "clinical", "Lâm sàng", ".NET 9", 5030, "Services:CatalogService", "CATALOG_SERVICE_URL"),
        new("booking-service", "booking-service", "Booking Service", "clinical", "Lâm sàng", ".NET 9", 5031, "Services:BookingService", "BOOKING_SERVICE_URL"),
        new("customer-service", "customer-service", "Customer Service", "clinical", "Lâm sàng", ".NET 9", 5032, "Services:CustomerService", "CUSTOMER_SERVICE_URL"),
        new("billing-service", "billing-service", "Billing Service", "commerce", "Thương mại & Báo cáo", ".NET 9", 5033, "Services:BillingService", "BILLING_SERVICE_URL"),
        new("notification-service", "notification-service", "Notification Service", "commerce", "Thương mại & Báo cáo", ".NET 9", 5034, "Services:NotificationService", "NOTIFICATION_SERVICE_URL"),
        new("report-service", "report-service", "Report Service", "commerce", "Thương mại & Báo cáo", ".NET 9", 5037, "Services:ReportService", "REPORT_SERVICE_URL")
    ];

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    /// <summary>
    /// Khởi tạo dịch vụ giám sát nền tảng với factory tạo HTTP client probe và cấu hình endpoint các service.
    /// </summary>
    /// <param name="httpClientFactory">Factory cung cấp named HttpClient `MonitoringHealthProbe`.</param>
    /// <param name="configuration">Cấu hình chứa các section `Services:*` của API Gateway.</param>
    public HttpPlatformMonitoringService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    /// <inheritdoc />
    public async Task<OwnerMonitoringHealthResponse> GetHealthAsync(
        string? group,
        string? status,
        string? search,
        CancellationToken cancellationToken)
    {
        var totalStopwatch = Stopwatch.StartNew();
        var checkedAtUtc = DateTimeOffset.UtcNow;

        var selfItem = new OwnerMicroserviceHealthItemResponse(
            Id: "api-gateway",
            Name: "api-gateway",
            DisplayName: "API Gateway",
            Group: "gateway",
            GroupLabel: "Cổng & Realtime",
            Runtime: ".NET 9",
            Port: 5018,
            Status: "healthy",
            LatencyMs: 1,
            ErrorRatePercent: 0.0,
            UptimePercent: 100.0,
            Note: "Self-check OK (API Gateway đang hoạt động)",
            CheckedAtUtc: checkedAtUtc);

        var httpClient = _httpClientFactory.CreateClient(ProbeHttpClientName);
        var downstreamTasks = DownstreamRegistry
            .Select(descriptor => ProbeServiceAsync(descriptor, httpClient, cancellationToken))
            .ToArray();

        var downstreamResults = await Task.WhenAll(downstreamTasks);

        var allServices = new List<OwnerMicroserviceHealthItemResponse>(1 + downstreamResults.Length)
        {
            selfItem
        };
        allServices.AddRange(downstreamResults);

        var filteredServices = ApplyFilters(allServices, group, status, search);

        var overallHealthyCount = allServices.Count(item => item.Status == "healthy");
        var overallDegradedCount = allServices.Count(item => item.Status == "degraded");
        var overallStatus = overallHealthyCount == allServices.Count
            ? "healthy"
            : overallHealthyCount <= 1 && overallDegradedCount == 0
                ? "offline"
                : "degraded";

        var healthyCount = filteredServices.Count(item => item.Status == "healthy");
        var degradedCount = filteredServices.Count(item => item.Status == "degraded");
        var offlineCount = filteredServices.Count(item => item.Status == "offline");
        var averageErrorRate = filteredServices.Count == 0
            ? 0.0
            : Math.Round(filteredServices.Average(item => item.ErrorRatePercent), 2);

        totalStopwatch.Stop();
        var gatewayLatencyMs = (int)Math.Max(1, totalStopwatch.ElapsedMilliseconds);

        return new OwnerMonitoringHealthResponse(
            OverallStatus: overallStatus,
            HealthyCount: healthyCount,
            DegradedCount: degradedCount,
            OfflineCount: offlineCount,
            TotalCount: filteredServices.Count,
            GatewayLatencyMs: gatewayLatencyMs,
            AverageErrorRatePercent: averageErrorRate,
            CheckedAtUtc: checkedAtUtc,
            Services: filteredServices,
            Infrastructure: BuildInfrastructureStatus(),
            Source: "api-gateway-probe");
    }

    private async Task<OwnerMicroserviceHealthItemResponse> ProbeServiceAsync(
        ServiceProbeDescriptor descriptor,
        HttpClient httpClient,
        CancellationToken cancellationToken)
    {
        var checkedAtUtc = DateTimeOffset.UtcNow;
        var rawBaseUrl = ResolveConfiguredBaseUrl(descriptor);

        if (string.IsNullOrWhiteSpace(rawBaseUrl))
        {
            return BuildOfflineItem(
                descriptor,
                descriptor.DefaultPort,
                latencyMs: 0,
                note: "Endpoint chưa được cấu hình",
                checkedAtUtc);
        }

        if (!Uri.TryCreate(rawBaseUrl.Trim(), UriKind.Absolute, out var baseUri)
            || (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
        {
            return BuildOfflineItem(
                descriptor,
                descriptor.DefaultPort,
                latencyMs: 0,
                note: "Cấu hình endpoint không hợp lệ",
                checkedAtUtc);
        }

        var port = baseUri.Port > 0 ? baseUri.Port : descriptor.DefaultPort;
        var probeUri = new Uri($"{baseUri.ToString().TrimEnd('/')}/health", UriKind.Absolute);
        var stopwatch = Stopwatch.StartNew();

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(PerProbeTimeout);

        try
        {
            using var response = await httpClient.GetAsync(
                probeUri,
                HttpCompletionOption.ResponseHeadersRead,
                timeoutCts.Token);

            stopwatch.Stop();
            var latencyMs = (int)Math.Max(1, stopwatch.ElapsedMilliseconds);

            if (response.IsSuccessStatusCode)
            {
                if (latencyMs > DegradedLatencyThresholdMs)
                {
                    return new OwnerMicroserviceHealthItemResponse(
                        descriptor.Id,
                        descriptor.Name,
                        descriptor.DisplayName,
                        descriptor.Group,
                        descriptor.GroupLabel,
                        descriptor.Runtime,
                        port,
                        Status: "degraded",
                        LatencyMs: latencyMs,
                        ErrorRatePercent: 0.0,
                        UptimePercent: 99.0,
                        Note: $"HTTP {(int)response.StatusCode} nhưng độ trễ cao ({latencyMs}ms)",
                        CheckedAtUtc: checkedAtUtc);
                }

                return new OwnerMicroserviceHealthItemResponse(
                    descriptor.Id,
                    descriptor.Name,
                    descriptor.DisplayName,
                    descriptor.Group,
                    descriptor.GroupLabel,
                    descriptor.Runtime,
                    port,
                    Status: "healthy",
                    LatencyMs: latencyMs,
                    ErrorRatePercent: 0.0,
                    UptimePercent: 100.0,
                    Note: $"HTTP {(int)response.StatusCode} OK ({latencyMs}ms)",
                    CheckedAtUtc: checkedAtUtc);
            }

            return new OwnerMicroserviceHealthItemResponse(
                descriptor.Id,
                descriptor.Name,
                descriptor.DisplayName,
                descriptor.Group,
                descriptor.GroupLabel,
                descriptor.Runtime,
                port,
                Status: "degraded",
                LatencyMs: latencyMs,
                ErrorRatePercent: 100.0,
                UptimePercent: 50.0,
                Note: $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase ?? "Non-2xx"})",
                CheckedAtUtc: checkedAtUtc);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            stopwatch.Stop();
            return BuildOfflineItem(
                descriptor,
                port,
                (int)stopwatch.ElapsedMilliseconds,
                "Service offline hoặc hết thời gian chờ (2s)",
                checkedAtUtc);
        }
        catch (HttpRequestException ex)
        {
            stopwatch.Stop();
            return BuildOfflineItem(
                descriptor,
                port,
                (int)stopwatch.ElapsedMilliseconds,
                $"Không thể kết nối: {ex.Message}",
                checkedAtUtc);
        }
        catch (UriFormatException)
        {
            stopwatch.Stop();
            return BuildOfflineItem(
                descriptor,
                descriptor.DefaultPort,
                0,
                "Cấu hình endpoint không hợp lệ",
                checkedAtUtc);
        }
        catch (InvalidOperationException)
        {
            stopwatch.Stop();
            return BuildOfflineItem(
                descriptor,
                descriptor.DefaultPort,
                0,
                "Cấu hình endpoint không hợp lệ",
                checkedAtUtc);
        }
    }

    private string? ResolveConfiguredBaseUrl(ServiceProbeDescriptor descriptor)
    {
        var section = _configuration.GetSection(descriptor.ConfigSection);
        var envVarName = section["BaseUrlEnvironmentVariable"];
        if (string.IsNullOrWhiteSpace(envVarName))
        {
            envVarName = descriptor.DefaultEnvironmentVariable;
        }

        var fromEnv = string.IsNullOrWhiteSpace(envVarName)
            ? null
            : Environment.GetEnvironmentVariable(envVarName);

        return !string.IsNullOrWhiteSpace(fromEnv)
            ? fromEnv
            : section["BaseUrl"];
    }

    private static IReadOnlyList<OwnerMicroserviceHealthItemResponse> ApplyFilters(
        IReadOnlyList<OwnerMicroserviceHealthItemResponse> services,
        string? group,
        string? status,
        string? search)
    {
        IEnumerable<OwnerMicroserviceHealthItemResponse> query = services;

        if (!string.IsNullOrWhiteSpace(group) && !string.Equals(group.Trim(), "all", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedGroup = group.Trim();
            query = query.Where(item => string.Equals(item.Group, normalizedGroup, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status.Trim(), "all", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedStatus = status.Trim();
            query = query.Where(item => string.Equals(item.Status, normalizedStatus, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();
            query = query.Where(item =>
                item.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.DisplayName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.Note.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.GroupLabel.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        return query.ToArray();
    }

    private static OwnerMicroserviceHealthItemResponse BuildOfflineItem(
        ServiceProbeDescriptor descriptor,
        int port,
        int latencyMs,
        string note,
        DateTimeOffset checkedAtUtc) => new(
            Id: descriptor.Id,
            Name: descriptor.Name,
            DisplayName: descriptor.DisplayName,
            Group: descriptor.Group,
            GroupLabel: descriptor.GroupLabel,
            Runtime: descriptor.Runtime,
            Port: port,
            Status: "offline",
            LatencyMs: latencyMs,
            ErrorRatePercent: 100.0,
            UptimePercent: 0.0,
            Note: note,
            CheckedAtUtc: checkedAtUtc);

    private static IReadOnlyList<OwnerInfrastructureHealthItemResponse> BuildInfrastructureStatus() =>
    [
        new(
            Name: "PostgreSQL",
            Engine: "PostgreSQL 16",
            Status: "unprobed",
            MetricLabel: "Probe",
            MetricValue: "Chưa kết nối",
            Detail: "API Gateway không truy vấn trực tiếp PostgreSQL; cần deep health probe từ các service nội bộ."),
        new(
            Name: "MongoDB",
            Engine: "MongoDB 7",
            Status: "unprobed",
            MetricLabel: "Probe",
            MetricValue: "Chưa kết nối",
            Detail: "API Gateway không truy vấn trực tiếp MongoDB; cần deep health probe từ Website CMS / Template Service."),
        new(
            Name: "Redis",
            Engine: "Redis 7",
            Status: "unprobed",
            MetricLabel: "Probe",
            MetricValue: "Chưa kết nối",
            Detail: "API Gateway không kết nối trực tiếp tới Redis; chưa gắn deep cache/backplane probe tại gateway."),
        new(
            Name: "Kafka",
            Engine: "Apache Kafka",
            Status: "unprobed",
            MetricLabel: "Probe",
            MetricValue: "Chưa kết nối",
            Detail: "API Gateway không kết nối trực tiếp tới Kafka; chưa gắn deep broker probe tại gateway.")
    ];

    private sealed record ServiceProbeDescriptor(
        string Id,
        string Name,
        string DisplayName,
        string Group,
        string GroupLabel,
        string Runtime,
        int DefaultPort,
        string ConfigSection,
        string DefaultEnvironmentVariable);
}
