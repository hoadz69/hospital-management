using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Monitoring;
using ApiGateway.Application.Templates;
using ApiGateway.Application.Tenants;
using ApiGateway.Infrastructure.Monitoring;
using ApiGateway.Infrastructure.Templates;
using ApiGateway.Infrastructure.Tenants;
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
/// Test HTTP boundary cho Gateway Owner Operations routes và typed client forwarding.
/// </summary>
public sealed class OwnerOperationsGatewayEndpointTests
{
    [Fact]
    public async Task OwnerTemplatesRoute_ValidOwnerRole_ForwardsQueryAndHeaders()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/owner/templates?search=dental&specialty=Nha%20khoa");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-owner-templates");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<OwnerTemplateListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("template-service", body.Source);
        Assert.Equal(1, fixture.TemplateClient.OwnerTemplatesCallCount);
        Assert.Equal("dental", fixture.TemplateClient.LastSearch);
        Assert.Equal("Nha khoa", fixture.TemplateClient.LastSpecialty);
        Assert.Equal(RoleNames.OwnerSuperAdmin, fixture.TemplateClient.LastOwnerRole);
        Assert.Equal("corr-owner-templates", fixture.TemplateClient.LastCorrelationId);
    }

    [Fact]
    public async Task OwnerAuditLogsRoute_ValidOwnerRole_ForwardsFiltersAndHeaders()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/owner/audit-logs?severity=critical&action=platform.settings_updated&tenant=smile&search=ssl&limit=25&offset=50");
        request.Headers.Add("X-Owner-Role", "OwnerSuperAdmin");
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-owner-audit");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<OwnerAuditLogListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("tenant-service-db", body.Source);
        Assert.Equal(1, fixture.TenantClient.AuditLogCallCount);
        Assert.Equal("critical", fixture.TenantClient.LastSeverity);
        Assert.Equal("platform.settings_updated", fixture.TenantClient.LastAction);
        Assert.Equal("smile", fixture.TenantClient.LastTenant);
        Assert.Equal("ssl", fixture.TenantClient.LastSearch);
        Assert.Equal(25, fixture.TenantClient.LastLimit);
        Assert.Equal(50, fixture.TenantClient.LastOffset);
        Assert.Equal("OwnerSuperAdmin", fixture.TenantClient.LastOwnerRole);
        Assert.Equal("corr-owner-audit", fixture.TenantClient.LastCorrelationId);
    }

    [Fact]
    public async Task OwnerPlatformSettingsRoutes_GetAndPut_ForwardHeadersActorAndPayload()
    {
        await using var fixture = await CreateGatewayFixtureAsync();

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, "/api/owner/platform-settings");
        getRequest.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        getRequest.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-settings-get");

        using var getResponse = await fixture.Client.SendAsync(getRequest);
        var getBody = await getResponse.Content.ReadFromJsonAsync<OwnerPlatformSettingsResponse>();

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.NotNull(getBody);
        Assert.Equal("clinicos.vn", getBody.DefaultSubdomainSuffix);
        Assert.Equal(1, fixture.TenantClient.GetSettingsCallCount);
        Assert.Equal("corr-settings-get", fixture.TenantClient.LastCorrelationId);

        var updatePayload = new UpdateOwnerPlatformSettingsRequest(
            DefaultSubdomainSuffix: "clinicos.vn",
            CnameTarget: "edge.clinicos.vn",
            TxtVerifyPrefix: "_clinicos",
            AutoSslEnabled: true,
            LinearAuditDays: 90,
            HipaaArchiveYears: 6,
            MaskPiiPayload: true,
            RequireAuditReason: true,
            PaymentProviders: [new PlatformToggleIntegrationDto("pay-vietqr", "VietQR", "QR / Bank", true, "Provider-free")],
            NotificationWorkers: [new PlatformToggleIntegrationDto("notif-realtime", "SignalR", "Realtime", true, "Active")],
            AuditReason: "Cập nhật chính sách audit định kỳ");

        using var putRequest = new HttpRequestMessage(HttpMethod.Put, "/api/owner/platform-settings")
        {
            Content = JsonContent.Create(updatePayload)
        };
        putRequest.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        putRequest.Headers.Add("X-Owner-Actor", "ops@clinicos.vn");
        putRequest.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-settings-put");

        using var putResponse = await fixture.Client.SendAsync(putRequest);
        var putBody = await putResponse.Content.ReadFromJsonAsync<OwnerPlatformSettingsResponse>();

        Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);
        Assert.NotNull(putBody);
        Assert.Equal("ops@clinicos.vn", putBody.UpdatedBy);
        Assert.Equal(1, fixture.TenantClient.UpdateSettingsCallCount);
        Assert.Equal("ops@clinicos.vn", fixture.TenantClient.LastOwnerActor);
        Assert.Equal(RoleNames.OwnerSuperAdmin, fixture.TenantClient.LastOwnerRole);
        Assert.Equal("corr-settings-put", fixture.TenantClient.LastCorrelationId);
    }

    [Fact]
    public async Task OwnerMonitoringHealthRoute_ValidOwnerRole_AggregatesAndFiltersThroughGateway()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/owner/monitoring/health?group=gateway");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<OwnerMonitoringHealthResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("api-gateway-probe", body.Source);
        Assert.Equal(2, body.TotalCount);
        Assert.All(body.Services, service => Assert.Equal("gateway", service.Group));
        Assert.Equal(4, body.Infrastructure.Count);
        Assert.All(body.Infrastructure, infra => Assert.Equal("unprobed", infra.Status));
    }

    [Theory]
    [InlineData("GET", "/api/owner/templates")]
    [InlineData("GET", "/api/owner/audit-logs")]
    [InlineData("GET", "/api/owner/monitoring/health")]
    [InlineData("GET", "/api/owner/platform-settings")]
    [InlineData("PUT", "/api/owner/platform-settings")]
    public async Task OwnerOperationsRoutes_MissingRoleWhenAnonymous_ReturnsForbiddenWithoutForwarding(
        string method,
        string path)
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(CreateSampleUpdateRequest());
        }

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.TemplateClient.OwnerTemplatesCallCount);
        Assert.Equal(0, fixture.TenantClient.AuditLogCallCount);
        Assert.Equal(0, fixture.TenantClient.GetSettingsCallCount);
        Assert.Equal(0, fixture.TenantClient.UpdateSettingsCallCount);
    }

    [Theory]
    [InlineData("GET", "/api/owner/templates")]
    [InlineData("GET", "/api/owner/audit-logs")]
    [InlineData("GET", "/api/owner/monitoring/health")]
    [InlineData("GET", "/api/owner/platform-settings")]
    [InlineData("PUT", "/api/owner/platform-settings")]
    public async Task OwnerOperationsRoutes_ClinicAdminUserSpoofingOwnerHeader_ReturnsForbiddenWithoutForwarding(
        string method,
        string path)
    {
        var clinicAdminPrincipal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "clinic-user-1"),
            new Claim(ClaimTypes.Email, "clinic@smile.vn"),
            new Claim(ClaimTypes.Role, RoleNames.ClinicAdmin)
        ], "TestBearer"));

        await using var fixture = await CreateGatewayFixtureAsync(clinicAdminPrincipal);
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(CreateSampleUpdateRequest());
        }

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.TemplateClient.OwnerTemplatesCallCount);
        Assert.Equal(0, fixture.TenantClient.AuditLogCallCount);
        Assert.Equal(0, fixture.TenantClient.GetSettingsCallCount);
        Assert.Equal(0, fixture.TenantClient.UpdateSettingsCallCount);
    }

    [Theory]
    [InlineData("GET", "/api/owner/templates")]
    [InlineData("GET", "/api/owner/audit-logs")]
    [InlineData("GET", "/api/owner/monitoring/health")]
    [InlineData("GET", "/api/owner/platform-settings")]
    [InlineData("PUT", "/api/owner/platform-settings")]
    public async Task OwnerOperationsRoutes_ClinicRoleHeaderWithOwnerRoleSpoofing_ReturnsForbiddenWithoutForwarding(
        string method,
        string path)
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add("X-Owner-Role", "OwnerSuperAdmin");
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(CreateSampleUpdateRequest());
        }

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.TemplateClient.OwnerTemplatesCallCount);
        Assert.Equal(0, fixture.TenantClient.AuditLogCallCount);
        Assert.Equal(0, fixture.TenantClient.GetSettingsCallCount);
        Assert.Equal(0, fixture.TenantClient.UpdateSettingsCallCount);
    }

    [Fact]
    public async Task OwnerOperationsRoutes_AuthenticatedOwnerSuperAdminWithoutHeader_SucceedsAndForwardsResolvedRoleAndActor()
    {
        var ownerPrincipal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "owner-1"),
            new Claim(ClaimTypes.Email, "superadmin@clinicos.vn"),
            new Claim(ClaimTypes.Role, RoleNames.OwnerSuperAdmin)
        ], "TestBearer"));

        await using var fixture = await CreateGatewayFixtureAsync(ownerPrincipal);
        using var putRequest = new HttpRequestMessage(HttpMethod.Put, "/api/owner/platform-settings")
        {
            Content = JsonContent.Create(CreateSampleUpdateRequest())
        };

        using var response = await fixture.Client.SendAsync(putRequest);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, fixture.TenantClient.UpdateSettingsCallCount);
        Assert.Equal(RoleNames.OwnerSuperAdmin, fixture.TenantClient.LastOwnerRole);
        Assert.Equal("superadmin@clinicos.vn", fixture.TenantClient.LastOwnerActor);
    }

    [Fact]
    public async Task HttpClients_BuildExpectedDownstreamPathsQueriesAndHeaders()
    {
        var handler = new CapturingHttpHandler();
        var templateClient = new TemplateServiceClient(new HttpClient(handler)
        {
            BaseAddress = new Uri("http://template-service")
        });

        using (await templateClient.ListOwnerTemplatesAsync("dental v3", "Nha khoa", RoleNames.OwnerSuperAdmin, "corr-1", CancellationToken.None))
        {
            Assert.Equal("/api/owner/templates?search=dental%20v3&specialty=Nha%20khoa", handler.LastRequest!.RequestUri!.PathAndQuery);
            Assert.Equal(RoleNames.OwnerSuperAdmin, handler.LastRequest.Headers.GetValues("X-Owner-Role").Single());
            Assert.Equal("corr-1", handler.LastRequest.Headers.GetValues("X-Correlation-Id").Single());
        }

        var tenantClient = new TenantServiceClient(new HttpClient(handler)
        {
            BaseAddress = new Uri("http://tenant-service")
        });

        using (await tenantClient.ListOwnerAuditLogsAsync("warning", "platform.settings_updated", "smile", "ssl", 20, 40, RoleNames.OwnerSuperAdmin, "corr-2", CancellationToken.None))
        {
            Assert.Equal(
                "/api/owner/audit-logs?severity=warning&action=platform.settings_updated&tenant=smile&search=ssl&limit=20&offset=40",
                handler.LastRequest!.RequestUri!.PathAndQuery);
            Assert.Equal(RoleNames.OwnerSuperAdmin, handler.LastRequest.Headers.GetValues("X-Owner-Role").Single());
            Assert.Equal("corr-2", handler.LastRequest.Headers.GetValues("X-Correlation-Id").Single());
        }

        using (await tenantClient.GetOwnerPlatformSettingsAsync(RoleNames.OwnerSuperAdmin, "corr-3", CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Get, handler.LastRequest!.Method);
            Assert.Equal("/api/owner/platform-settings", handler.LastRequest.RequestUri!.PathAndQuery);
        }

        using (await tenantClient.UpdateOwnerPlatformSettingsAsync(
            CreateSampleUpdateRequest(),
            RoleNames.OwnerSuperAdmin,
            "owner@clinicos.vn",
            "corr-4",
            CancellationToken.None))
        {
            Assert.Equal(HttpMethod.Put, handler.LastRequest!.Method);
            Assert.Equal("/api/owner/platform-settings", handler.LastRequest.RequestUri!.PathAndQuery);
            Assert.Equal(RoleNames.OwnerSuperAdmin, handler.LastRequest.Headers.GetValues("X-Owner-Role").Single());
            Assert.Equal("owner@clinicos.vn", handler.LastRequest.Headers.GetValues("X-Owner-Actor").Single());
            Assert.Equal("corr-4", handler.LastRequest.Headers.GetValues("X-Correlation-Id").Single());
        }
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
        AuditReason: "Kiểm tra gateway");

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync(ClaimsPrincipal? principal = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        var templateClient = new RecordingTemplateServiceClient();
        var tenantClient = new RecordingTenantServiceClient();
        var monitoringConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Services:RealtimeGateway:BaseUrl"] = "http://localhost:5035"
            })
            .Build();
        var monitoringService = new HttpPlatformMonitoringService(
            new OkHttpClientFactory(),
            monitoringConfig);

        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(templateClient);
        builder.Services.AddSingleton<ITemplateServiceClient>(sp => sp.GetRequiredService<RecordingTemplateServiceClient>());
        builder.Services.AddSingleton(tenantClient);
        builder.Services.AddSingleton<ITenantServiceClient>(sp => sp.GetRequiredService<RecordingTenantServiceClient>());
        builder.Services.AddSingleton<IPlatformMonitoringService>(monitoringService);

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        if (principal is not null)
        {
            app.Use(async (context, next) =>
            {
                context.User = principal;
                await next();
            });
        }

        app.UseRouting();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapOwnerOperationsGatewayEndpoints();

        await app.StartAsync();
        return new GatewayFixture(app, app.GetTestClient(), templateClient, tenantClient);
    }

    private sealed class OkHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new OkHandler(), disposeHandler: true);

        private sealed class OkHandler : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
                => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private sealed class CapturingHttpHandler : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { ok = true })
            });
        }
    }

    private sealed class RecordingTemplateServiceClient : ITemplateServiceClient
    {
        public int OwnerTemplatesCallCount { get; private set; }
        public string? LastSearch { get; private set; }
        public string? LastSpecialty { get; private set; }
        public string? LastOwnerRole { get; private set; }
        public string? LastCorrelationId { get; private set; }

        public Task<HttpResponseMessage> ListOwnerTemplatesAsync(
            string? search,
            string? specialty,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            OwnerTemplatesCallCount++;
            LastSearch = search;
            LastSpecialty = specialty;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new OwnerTemplateListResponse([], 0, 0, "template-service"))
            });
        }

        public Task<HttpResponseMessage> ListTemplatesAsync(string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetTemplateAsync(string templateKey, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ApplyTemplateAsOwnerAsync(Guid tenantId, OwnerApplyTemplateRequest request, string? ownerRole, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ApplyTemplateAsync(Guid tenantId, ApplyTemplateRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetActiveTemplateAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> PreviewDiffAsync(Guid tenantId, ApplyTemplateRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class RecordingTenantServiceClient : ITenantServiceClient
    {
        public int AuditLogCallCount { get; private set; }
        public int GetSettingsCallCount { get; private set; }
        public int UpdateSettingsCallCount { get; private set; }
        public string? LastSeverity { get; private set; }
        public string? LastAction { get; private set; }
        public string? LastTenant { get; private set; }
        public string? LastSearch { get; private set; }
        public int? LastLimit { get; private set; }
        public int? LastOffset { get; private set; }
        public string? LastOwnerRole { get; private set; }
        public string? LastOwnerActor { get; private set; }
        public string? LastCorrelationId { get; private set; }

        public Task<HttpResponseMessage> ListOwnerAuditLogsAsync(
            string? severity,
            string? action,
            string? tenant,
            string? search,
            int? limit,
            int? offset,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            AuditLogCallCount++;
            LastSeverity = severity;
            LastAction = action;
            LastTenant = tenant;
            LastSearch = search;
            LastLimit = limit;
            LastOffset = offset;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new OwnerAuditLogListResponse([], 0, limit ?? 50, offset ?? 0, 0, 0, "tenant-service-db"))
            });
        }

        public Task<HttpResponseMessage> GetOwnerPlatformSettingsAsync(
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            GetSettingsCallCount++;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(BuildSettingsResponse(null, null))
            });
        }

        public Task<HttpResponseMessage> UpdateOwnerPlatformSettingsAsync(
            UpdateOwnerPlatformSettingsRequest request,
            string? ownerRole,
            string? ownerActor,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            UpdateSettingsCallCount++;
            LastOwnerRole = ownerRole;
            LastOwnerActor = ownerActor;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(BuildSettingsResponse(ownerActor ?? "owner.super_admin", request.AuditReason))
            });
        }

        private static OwnerPlatformSettingsResponse BuildSettingsResponse(string? updatedBy, string? auditReason) => new(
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
            UpdatedAtUtc: DateTimeOffset.UtcNow,
            UpdatedBy: updatedBy,
            LastAuditReason: auditReason,
            Source: "tenant-service-db");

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

    private sealed record GatewayFixture(
        WebApplication App,
        HttpClient Client,
        RecordingTemplateServiceClient TemplateClient,
        RecordingTenantServiceClient TenantClient) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
