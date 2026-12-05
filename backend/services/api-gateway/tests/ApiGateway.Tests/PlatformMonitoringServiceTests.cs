using System.Net;
using ApiGateway.Infrastructure.Monitoring;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Unit test cho <see cref="HttpPlatformMonitoringService"/>: probe đồng thời 12 service, port động, bộ lọc và xử lý lỗi an toàn.
/// </summary>
public sealed class PlatformMonitoringServiceTests
{
    [Fact]
    public async Task GetHealthAsync_AllServicesHealthy_ReturnsAll13HealthyAndUnprobedInfrastructure()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Services:RealtimeGateway:BaseUrl"] = "http://localhost:15035",
            ["Services:IdentityService:BaseUrl"] = "http://localhost:15283",
            ["Services:TenantService:BaseUrl"] = "http://localhost:15006",
            ["Services:DomainService:BaseUrl"] = "http://localhost:15020",
            ["Services:WebsiteCmsService:BaseUrl"] = "http://localhost:15010",
            ["Services:TemplateService:BaseUrl"] = "http://localhost:15011",
            ["Services:CatalogService:BaseUrl"] = "http://localhost:15030",
            ["Services:BookingService:BaseUrl"] = "http://localhost:15031",
            ["Services:CustomerService:BaseUrl"] = "http://localhost:15032",
            ["Services:BillingService:BaseUrl"] = "http://localhost:15033",
            ["Services:NotificationService:BaseUrl"] = "http://localhost:15034",
            ["Services:ReportService:BaseUrl"] = "http://localhost:15037"
        });

        var handler = new RoutingProbeHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));
        var service = new HttpPlatformMonitoringService(new StubHttpClientFactory(handler), configuration);

        var result = await service.GetHealthAsync(group: null, status: null, search: null, CancellationToken.None);

        Assert.Equal("healthy", result.OverallStatus);
        Assert.Equal(13, result.TotalCount);
        Assert.Equal(13, result.HealthyCount);
        Assert.Equal(0, result.DegradedCount);
        Assert.Equal(0, result.OfflineCount);
        Assert.Equal(0.0, result.AverageErrorRatePercent);
        Assert.Equal("api-gateway-probe", result.Source);
        Assert.Equal(13, result.Services.Count);

        var tenant = Assert.Single(result.Services, item => item.Id == "tenant-service");
        Assert.Equal(15006, tenant.Port);
        Assert.Equal("healthy", tenant.Status);

        var realtime = Assert.Single(result.Services, item => item.Id == "realtime-gateway");
        Assert.Equal(15035, realtime.Port);

        Assert.Equal(4, result.Infrastructure.Count);
        Assert.All(result.Infrastructure, infra =>
        {
            Assert.Equal("unprobed", infra.Status);
            Assert.Equal("Chưa kết nối", infra.MetricValue);
        });
    }

    [Fact]
    public async Task GetHealthAsync_MixedOfflineDegradedAndUnconfigured_NeverThrowsAndMapsStatusesAccurately()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Services:RealtimeGateway:BaseUrl"] = "http://localhost:5035",
            ["Services:IdentityService:BaseUrl"] = "http://localhost:5283",
            ["Services:TenantService:BaseUrl"] = "http://localhost:5006",
            ["Services:DomainService:BaseUrl"] = "http://localhost:5020",
            ["Services:WebsiteCmsService:BaseUrl"] = "", // chưa cấu hình -> offline
            ["Services:TemplateService:BaseUrl"] = "not-a-valid-uri", // không hợp lệ -> offline
            ["Services:CatalogService:BaseUrl"] = "http://localhost:5030",
            ["Services:BookingService:BaseUrl"] = "http://localhost:5031",
            ["Services:CustomerService:BaseUrl"] = "http://localhost:5032",
            ["Services:BillingService:BaseUrl"] = "http://localhost:5033",
            ["Services:NotificationService:BaseUrl"] = "http://localhost:5034",
            ["Services:ReportService:BaseUrl"] = "http://localhost:5037"
        });

        var handler = new RoutingProbeHandler(request =>
        {
            return request.RequestUri!.Port switch
            {
                5035 => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)), // degraded
                5030 => throw new HttpRequestException("Connection refused"), // offline
                5031 => throw new TaskCanceledException("Simulated timeout"), // offline
                5032 => throw new OperationCanceledException("Simulated probe cancellation"), // offline
                _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK))
            };
        });

        var service = new HttpPlatformMonitoringService(new StubHttpClientFactory(handler), configuration);

        var result = await service.GetHealthAsync(group: null, status: null, search: null, CancellationToken.None);

        Assert.Equal("degraded", result.OverallStatus);
        Assert.Equal(13, result.TotalCount);
        Assert.Equal(7, result.HealthyCount);
        Assert.Equal(1, result.DegradedCount);
        Assert.Equal(5, result.OfflineCount);

        var realtime = Assert.Single(result.Services, item => item.Id == "realtime-gateway");
        Assert.Equal("degraded", realtime.Status);

        var cms = Assert.Single(result.Services, item => item.Id == "website-cms-service");
        Assert.Equal("offline", cms.Status);
        Assert.Equal(5010, cms.Port);
        Assert.Equal("Endpoint chưa được cấu hình", cms.Note);

        var template = Assert.Single(result.Services, item => item.Id == "template-service");
        Assert.Equal("offline", template.Status);
        Assert.Equal(5011, template.Port);
        Assert.Equal("Cấu hình endpoint không hợp lệ", template.Note);

        var catalog = Assert.Single(result.Services, item => item.Id == "catalog-service");
        Assert.Equal("offline", catalog.Status);

        var booking = Assert.Single(result.Services, item => item.Id == "booking-service");
        Assert.Equal("offline", booking.Status);
        Assert.Equal("Service offline hoặc hết thời gian chờ (2s)", booking.Note);

        var customer = Assert.Single(result.Services, item => item.Id == "customer-service");
        Assert.Equal("offline", customer.Status);
        Assert.Equal("Service offline hoặc hết thời gian chờ (2s)", customer.Note);
    }

    [Fact]
    public async Task GetHealthAsync_OuterCancellationRequested_RethrowsOperationCanceledException()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Services:TenantService:BaseUrl"] = "http://localhost:5006"
        });

        using var outerCts = new CancellationTokenSource();
        outerCts.Cancel();

        var handler = new RoutingProbeHandler(_ => throw new OperationCanceledException(outerCts.Token));
        var service = new HttpPlatformMonitoringService(new StubHttpClientFactory(handler), configuration);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.GetHealthAsync(group: null, status: null, search: null, outerCts.Token));
    }

    [Fact]
    public async Task GetHealthAsync_AllDownstreamOffline_ReturnsOfflineOverallStatus()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>());
        var handler = new RoutingProbeHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));
        var service = new HttpPlatformMonitoringService(new StubHttpClientFactory(handler), configuration);

        var result = await service.GetHealthAsync(group: null, status: null, search: null, CancellationToken.None);

        Assert.Equal("offline", result.OverallStatus);
        Assert.Equal(1, result.HealthyCount); // chỉ self api-gateway
        Assert.Equal(12, result.OfflineCount);
        Assert.Equal(13, result.TotalCount);
    }

    [Fact]
    public async Task GetHealthAsync_AppliesGroupStatusAndSearchFilters()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Services:CatalogService:BaseUrl"] = "http://localhost:5030",
            ["Services:BookingService:BaseUrl"] = "http://localhost:5031",
            ["Services:CustomerService:BaseUrl"] = ""
        });

        var handler = new RoutingProbeHandler(request => request.RequestUri!.Port switch
        {
            5030 => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)),
            5031 => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)),
            _ => throw new HttpRequestException("Down")
        });

        var service = new HttpPlatformMonitoringService(new StubHttpClientFactory(handler), configuration);

        var clinicalOnly = await service.GetHealthAsync(group: "clinical", status: "all", search: null, CancellationToken.None);
        Assert.Equal(3, clinicalOnly.TotalCount);
        Assert.All(clinicalOnly.Services, item => Assert.Equal("clinical", item.Group));

        var degradedOnly = await service.GetHealthAsync(group: "clinical", status: "degraded", search: "Booking", CancellationToken.None);
        var booking = Assert.Single(degradedOnly.Services);
        Assert.Equal("booking-service", booking.Id);
        Assert.Equal(1, degradedOnly.DegradedCount);
        Assert.Equal(1, degradedOnly.TotalCount);
    }

    private static IConfiguration BuildConfiguration(IDictionary<string, string?> values)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name)
        {
            Assert.Equal(HttpPlatformMonitoringService.ProbeHttpClientName, name);
            return new HttpClient(handler, disposeHandler: false);
        }
    }

    private sealed class RoutingProbeHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return responder(request);
        }
    }
}
