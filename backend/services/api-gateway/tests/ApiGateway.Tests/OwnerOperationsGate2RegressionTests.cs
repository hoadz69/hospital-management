using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Monitoring;
using ApiGateway.Application.Templates;
using ApiGateway.Application.Tenants;
using ApiGateway.Infrastructure.Monitoring;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Monitoring;
using ClinicSaaS.Contracts.Templates;
using ClinicSaaS.Contracts.Tenancy;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Regression tests bổ sung từ Gate 2 Challenge cho Phase A (OWNER-OPS-API-01) trên API Gateway.
/// </summary>
public sealed class OwnerOperationsGate2RegressionTests
{
    [Theory]
    [InlineData("GET", "/api/owner/templates")]
    [InlineData("GET", "/api/owner/audit-logs")]
    [InlineData("GET", "/api/owner/monitoring/health")]
    [InlineData("GET", "/api/owner/platform-settings")]
    [InlineData("PUT", "/api/owner/platform-settings")]
    public async Task OwnerOperationsRoutes_BearerClinicAdminJwtWithSpoofedOwnerHeader_ReturnsForbidden(
        string method,
        string path)
    {
        await using var fixture = await CreateRealPipelineFixtureAsync();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Add("Authorization", $"Bearer {CreateUnsignedJwt(RoleNames.ClinicAdmin)}");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(CreateSampleUpdateRequest());
        }

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/owner/templates")]
    [InlineData("GET", "/api/owner/audit-logs")]
    [InlineData("GET", "/api/owner/monitoring/health")]
    [InlineData("GET", "/api/owner/platform-settings")]
    [InlineData("PUT", "/api/owner/platform-settings")]
    public async Task OwnerOperationsRoutes_ClinicRoleHeaderWithSpoofedOwnerHeader_ReturnsForbidden(
        string method,
        string path)
    {
        await using var fixture = await CreateRealPipelineFixtureAsync();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(CreateSampleUpdateRequest());
        }

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task HttpPlatformMonitoringService_ConcurrentTimeoutProbes_CompletesWithinSingleProbeWindow()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Services:RealtimeGateway:BaseUrl"] = "http://localhost:5035",
                ["Services:IdentityService:BaseUrl"] = "http://localhost:5283",
                ["Services:TenantService:BaseUrl"] = "http://localhost:5006",
                ["Services:DomainService:BaseUrl"] = "http://localhost:5020",
                ["Services:WebsiteCmsService:BaseUrl"] = "http://localhost:5010",
                ["Services:TemplateService:BaseUrl"] = "http://localhost:5011",
                ["Services:CatalogService:BaseUrl"] = "http://localhost:5030",
                ["Services:BookingService:BaseUrl"] = "http://localhost:5031",
                ["Services:CustomerService:BaseUrl"] = "http://localhost:5032",
                ["Services:BillingService:BaseUrl"] = "http://localhost:5033",
                ["Services:NotificationService:BaseUrl"] = "http://localhost:5034",
                ["Services:ReportService:BaseUrl"] = "http://localhost:5037"
            })
            .Build();

        var service = new HttpPlatformMonitoringService(
            new StubHttpClientFactory(new HangingProbeHandler()),
            configuration);

        var stopwatch = Stopwatch.StartNew();
        var result = await service.GetHealthAsync(null, null, null, CancellationToken.None);
        stopwatch.Stop();

        Assert.Equal("offline", result.OverallStatus);
        Assert.Equal(12, result.OfflineCount);
        Assert.Equal(1, result.HealthyCount);
        Assert.True(
            stopwatch.Elapsed < TimeSpan.FromSeconds(5),
            $"Concurrent probe should complete near the 2s per-probe timeout, took {stopwatch.ElapsedMilliseconds}ms.");
    }

    [Fact]
    public async Task HttpPlatformMonitoringService_EmptyFilterMatch_ReturnsZeroAverageErrorRateWithoutThrowing()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Services:CatalogService:BaseUrl"] = "http://localhost:5030"
            })
            .Build();

        var service = new HttpPlatformMonitoringService(
            new StubHttpClientFactory(new OkProbeHandler()),
            configuration);

        var result = await service.GetHealthAsync(
            group: "clinical",
            status: "healthy",
            search: "nonexistent-service-xyz",
            CancellationToken.None);

        Assert.Equal(0, result.TotalCount);
        Assert.Empty(result.Services);
        Assert.Equal(0.0, result.AverageErrorRatePercent);
    }

    [Fact]
    public async Task HttpPlatformMonitoringService_NonTaskOperationCanceledException_MapsToOfflineInsteadOfThrowing()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Services:CatalogService:BaseUrl"] = "http://localhost:5030"
            })
            .Build();

        var service = new HttpPlatformMonitoringService(
            new StubHttpClientFactory(new OperationCanceledProbeHandler()),
            configuration);

        var result = await service.GetHealthAsync(null, null, null, CancellationToken.None);

        var catalog = Assert.Single(result.Services, item => item.Id == "catalog-service");
        Assert.Equal("offline", catalog.Status);
    }

    private static string CreateUnsignedJwt(string role)
    {
        var header = Base64UrlEncode("""{"alg":"none","typ":"JWT"}""");
        var payload = Base64UrlEncode(JsonSerializer.Serialize(new
        {
            sub = "clinic-user-1",
            email = "clinic@smile.vn",
            role,
            tenant_id = "11111111-1111-1111-1111-111111111111"
        }));
        return $"{header}.{payload}.sig";
    }

    private static string Base64UrlEncode(string json)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(json))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static UpdateOwnerPlatformSettingsRequest CreateSampleUpdateRequest() => new(
        DefaultSubdomainSuffix: "clinicos.vn",
        CnameTarget: "edge.clinicos.vn",
        TxtVerifyPrefix: "_clinicos",
        AutoSslEnabled: true,
        LinearAuditDays: 90,
        HipaaArchiveYears: 6,
        MaskPiiPayload: true,
        RequireAuditReason: true,
        PaymentProviders: [],
        NotificationWorkers: [],
        AuditReason: "Kiểm tra anti-spoofing");

    private static async Task<RealPipelineFixture> CreateRealPipelineFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton<ITemplateServiceClient, StubTemplateServiceClient>();
        builder.Services.AddSingleton<ITenantServiceClient, StubTenantServiceClient>();
        builder.Services.AddSingleton<IPlatformMonitoringService>(
            new HttpPlatformMonitoringService(
                new StubHttpClientFactory(new OkProbeHandler()),
                new ConfigurationBuilder().Build()));

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapOwnerOperationsGatewayEndpoints();

        await app.StartAsync();
        return new RealPipelineFixture(app, app.GetTestClient());
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class OkProbeHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
    }

    private sealed class HangingProbeHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    private sealed class OperationCanceledProbeHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw new OperationCanceledException("Simulated inner cancellation");
    }

    private sealed class StubTemplateServiceClient : ITemplateServiceClient
    {
        public Task<HttpResponseMessage> ListOwnerTemplatesAsync(string? search, string? specialty, string? ownerRole, string? correlationId, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new OwnerTemplateListResponse([], 0, 0, "template-service"))
            });

        public Task<HttpResponseMessage> ListTemplatesAsync(string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetTemplateAsync(string templateKey, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ApplyTemplateAsOwnerAsync(Guid tenantId, OwnerApplyTemplateRequest request, string? ownerRole, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ApplyTemplateAsync(Guid tenantId, ApplyTemplateRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetActiveTemplateAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> PreviewDiffAsync(Guid tenantId, ApplyTemplateRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class StubTenantServiceClient : ITenantServiceClient
    {
        public Task<HttpResponseMessage> ListOwnerAuditLogsAsync(string? severity, string? action, string? tenant, string? search, int? limit, int? offset, string? ownerRole, string? correlationId, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new OwnerAuditLogListResponse([], 0, limit ?? 50, offset ?? 0, 0, 0, "tenant-service-db"))
            });

        public Task<HttpResponseMessage> GetOwnerPlatformSettingsAsync(string? ownerRole, string? correlationId, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new OwnerPlatformSettingsResponse("clinicos.vn", "edge.clinicos.vn", "_clinicos", true, 90, 6, true, true, [], [], DateTimeOffset.UtcNow, "system", null, "tenant-service-db"))
            });

        public Task<HttpResponseMessage> UpdateOwnerPlatformSettingsAsync(UpdateOwnerPlatformSettingsRequest request, string? ownerRole, string? ownerActor, string? correlationId, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new OwnerPlatformSettingsResponse("clinicos.vn", "edge.clinicos.vn", "_clinicos", true, 90, 6, true, true, [], [], DateTimeOffset.UtcNow, ownerActor, request.AuditReason, "tenant-service-db"))
            });

        public Task<HttpResponseMessage> CreateTenantAsync(CreateTenantRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListTenantsAsync(string? status, string? search, int? limit, int? offset, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetTenantByIdAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetPublicTenantStatusAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> UpdateTenantStatusAsync(Guid tenantId, UpdateTenantStatusRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListTenantDomainDnsSslStatesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> RetryTenantDomainDnsAsync(Guid tenantId, Guid domainId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetTenantDomainSslStatusAsync(Guid tenantId, Guid domainId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> RequestTenantDomainSslIssuanceAsync(Guid tenantId, Guid domainId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListOwnerPlansAsync(string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListOwnerModulesAsync(string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListOwnerTenantPlanAssignmentsAsync(string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> BulkChangeOwnerTenantPlansAsync(BulkChangeTenantPlanRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetTenantSystemSettingsAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> UpdateTenantSystemSettingsAsync(Guid tenantId, UpsertTenantSystemSettingsRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed record RealPipelineFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
