using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Api.Middleware;
using ApiGateway.Application;
using ApiGateway.Application.Billing;
using ApiGateway.Application.Customer;
using ApiGateway.Application.Reports;
using ApiGateway.Application.Tenants;
using ApiGateway.Infrastructure;
using ApiGateway.Infrastructure.Billing;
using ApiGateway.Infrastructure.Customer;
using ApiGateway.Infrastructure.Http;
using ApiGateway.Infrastructure.Reports;
using ApiGateway.Infrastructure.Tenants;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Test HTTP boundary &amp; end-to-end header forwarding cho toàn bộ Wave 2 API Gateway routes
/// (EMR APSO, Clinic Billing, Dashboard Overview và Tenant System Settings).
/// </summary>
public sealed class Wave2GatewayEndpointsTests
{
    [Fact]
    public void MapWave2Routes_RegistersClinicAdminTenantScopeMetadataForAll18Routes()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.Services.AddApiGatewayApplication();
        builder.Services.AddApiGatewayInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Services:TenantService:BaseUrl"] = "http://localhost:5006",
            ["Services:WebsiteCmsService:BaseUrl"] = "http://localhost:5010",
            ["Services:TemplateService:BaseUrl"] = "http://localhost:5011",
            ["Services:DomainService:BaseUrl"] = "http://localhost:5020",
            ["Services:CatalogService:BaseUrl"] = "http://localhost:5030",
            ["Services:BookingService:BaseUrl"] = "http://localhost:5031",
            ["Services:CustomerService:BaseUrl"] = "http://localhost:5032",
            ["Services:BillingService:BaseUrl"] = "http://localhost:5033",
            ["Services:NotificationService:BaseUrl"] = "http://localhost:5034",
            ["Services:RealtimeGateway:BaseUrl"] = "http://localhost:5035",
            ["Services:ReportService:BaseUrl"] = "http://localhost:5037",
            ["Services:IdentityService:BaseUrl"] = "http://localhost:5283"
        }).Build());

        var app = builder.Build();
        app.MapCustomerGatewayEndpoints();
        app.MapClinicBillingGatewayEndpoints();
        app.MapReportGatewayEndpoints();
        app.MapTenantEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .ToArray();

        var expectedRoutes = new (string Method, string Route)[]
        {
            // EMR APSO (7 routes)
            ("GET", "/api/tenants/{tenantId:guid}/clinical-records"),
            ("GET", "/api/tenants/{tenantId:guid}/clinical-records/{recordId:guid}"),
            ("POST", "/api/tenants/{tenantId:guid}/clinical-records"),
            ("PUT", "/api/tenants/{tenantId:guid}/clinical-records/{recordId:guid}"),
            ("POST", "/api/tenants/{tenantId:guid}/clinical-records/{recordId:guid}/sign"),
            ("POST", "/api/tenants/{tenantId:guid}/clinical-records/{recordId:guid}/prescriptions"),
            ("POST", "/api/tenants/{tenantId:guid}/clinical-records/{recordId:guid}/attachments"),

            // Clinic Billing (8 routes)
            ("GET", "/api/tenants/{tenantId:guid}/clinic-billing/invoices"),
            ("GET", "/api/tenants/{tenantId:guid}/clinic-billing/invoices/{invoiceId:guid}"),
            ("POST", "/api/tenants/{tenantId:guid}/clinic-billing/invoices"),
            ("GET", "/api/tenants/{tenantId:guid}/clinic-billing/payments"),
            ("POST", "/api/tenants/{tenantId:guid}/clinic-billing/invoices/{invoiceId:guid}/payments"),
            ("POST", "/api/tenants/{tenantId:guid}/clinic-billing/payments/{paymentId:guid}/refund-requests"),
            ("POST", "/api/tenants/{tenantId:guid}/clinic-billing/payments/{paymentId:guid}/refund-complete"),
            ("GET", "/api/tenants/{tenantId:guid}/clinic-billing/revenue"),

            // Dashboard Overview (1 route)
            ("GET", "/api/tenants/{tenantId:guid}/dashboard/overview"),

            // System Settings (2 routes)
            ("GET", "/api/tenants/{tenantId:guid}/system-settings"),
            ("PUT", "/api/tenants/{tenantId:guid}/system-settings")
        };

        foreach (var (method, route) in expectedRoutes)
        {
            var matches = endpoints
                .Where(candidate => string.Equals(candidate.RoutePattern.RawText?.TrimEnd('/'), route.TrimEnd('/'), StringComparison.Ordinal)
                    && candidate.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains(method) == true)
                .ToArray();
            var endpoint = Assert.Single(matches);
            var roleMetadata = endpoint.Metadata.GetMetadata<RequiredRoleMetadata>();
            var scopeMetadata = endpoint.Metadata.GetMetadata<TenantScopeMetadata>();

            Assert.NotNull(roleMetadata);
            Assert.Contains(RoleNames.ClinicAdmin, roleMetadata.Roles);
            Assert.NotNull(scopeMetadata);
            Assert.Equal(TenantEndpointScope.Tenant, scopeMetadata.Scope);
        }
    }

    [Fact]
    public async Task AllWave2Routes_MissingTenantContext_ReturnBadRequestWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var recordId = Guid.NewGuid();

        var routes = new (HttpMethod Method, string Path)[]
        {
            (HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records"),
            (HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records/{recordId}"),
            (HttpMethod.Get, $"/api/tenants/{tenantId}/clinic-billing/invoices"),
            (HttpMethod.Get, $"/api/tenants/{tenantId}/clinic-billing/revenue"),
            (HttpMethod.Get, $"/api/tenants/{tenantId}/dashboard/overview"),
            (HttpMethod.Get, $"/api/tenants/{tenantId}/system-settings")
        };

        foreach (var (method, path) in routes)
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

            using var response = await fixture.Client.SendAsync(request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        Assert.Empty(fixture.Downstream.Requests);
    }

    [Fact]
    public async Task AllWave2Routes_TenantMismatch_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        var id = Guid.NewGuid();

        var routes = new (HttpMethod Method, string Path)[]
        {
            (HttpMethod.Get, $"/api/tenants/{routeTenantId}/clinical-records"),
            (HttpMethod.Get, $"/api/tenants/{routeTenantId}/clinical-records/{id}"),
            (HttpMethod.Get, $"/api/tenants/{routeTenantId}/clinic-billing/invoices"),
            (HttpMethod.Get, $"/api/tenants/{routeTenantId}/clinic-billing/payments"),
            (HttpMethod.Get, $"/api/tenants/{routeTenantId}/dashboard/overview"),
            (HttpMethod.Get, $"/api/tenants/{routeTenantId}/system-settings")
        };

        foreach (var (method, path) in routes)
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Add("X-Tenant-Id", headerTenantId.ToString("D"));
            request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

            using var response = await fixture.Client.SendAsync(request);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        Assert.Empty(fixture.Downstream.Requests);
    }

    [Theory]
    [InlineData("patient")]
    [InlineData("public.tenant")]
    [InlineData("owner.super_admin")]
    public async Task AllWave2Routes_NonClinicAdminClinicRoleHeader_ReturnsForbiddenWithoutForwarding(string roleHeader)
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var id = Guid.NewGuid();

        var routes = new (HttpMethod Method, string Path, object? Body)[]
        {
            (HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records", null),
            (HttpMethod.Post, $"/api/tenants/{tenantId}/clinical-records", new { visitSummary = "test" }),
            (HttpMethod.Get, $"/api/tenants/{tenantId}/clinic-billing/invoices", null),
            (HttpMethod.Post, $"/api/tenants/{tenantId}/clinic-billing/payments/{id}/refund-complete", new { auditReason = "test" }),
            (HttpMethod.Get, $"/api/tenants/{tenantId}/dashboard/overview", null),
            (HttpMethod.Get, $"/api/tenants/{tenantId}/system-settings", null),
            (HttpMethod.Put, $"/api/tenants/{tenantId}/system-settings", Wave2GatewayServiceClientsTests.BuildSampleSystemSettingsRequest())
        };

        foreach (var (method, path, body) in routes)
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
            request.Headers.Add("X-Clinic-Role", roleHeader);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            using var response = await fixture.Client.SendAsync(request);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        Assert.Empty(fixture.Downstream.Requests);
    }

    [Theory]
    [InlineData("patient")]
    [InlineData("public.tenant")]
    [InlineData("owner.super_admin")]
    public async Task AllWave2Routes_NonClinicAdminJwtRole_ReturnsForbiddenWithoutForwarding(string jwtRole)
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var token = BuildUnsignedJwt(tenantId, jwtRole);

        var paths = new[]
        {
            $"/api/tenants/{tenantId}/clinical-records",
            $"/api/tenants/{tenantId}/clinic-billing/invoices",
            $"/api/tenants/{tenantId}/dashboard/overview",
            $"/api/tenants/{tenantId}/system-settings"
        };

        foreach (var path in paths)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Add("Authorization", $"Bearer {token}");

            using var response = await fixture.Client.SendAsync(request);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        Assert.Empty(fixture.Downstream.Requests);
    }

    [Fact]
    public async Task EmrApsoRoutes_ValidClinicAdmin_ForwardsAll7RoutesAndHeaders()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var recordId = Guid.NewGuid();

        var cases = new (HttpMethod Method, string GatewayPath, string ExpectedDownstreamPath, object? Body)[]
        {
            (HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records?patientId={patientId}&limit=10", $"/api/tenants/{tenantId}/clinical-records?patientId={patientId}&limit=10", null),
            (HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records/{recordId}", $"/api/tenants/{tenantId}/clinical-records/{recordId}", null),
            (HttpMethod.Post, $"/api/tenants/{tenantId}/clinical-records", $"/api/tenants/{tenantId}/clinical-records", new { patientId, visitSummary = "Kham noi", doctorName = "BS An" }),
            (HttpMethod.Put, $"/api/tenants/{tenantId}/clinical-records/{recordId}", $"/api/tenants/{tenantId}/clinical-records/{recordId}", new { visitSummary = "Kham noi", doctorName = "BS An", assessmentText = "A", planText = "P", subjectiveText = "S", objectiveText = "O", isAmendment = false }),
            (HttpMethod.Post, $"/api/tenants/{tenantId}/clinical-records/{recordId}/sign", $"/api/tenants/{tenantId}/clinical-records/{recordId}/sign", new { signedBy = "BS An", auditReason = "Hoan tat kham" }),
            (HttpMethod.Post, $"/api/tenants/{tenantId}/clinical-records/{recordId}/prescriptions", $"/api/tenants/{tenantId}/clinical-records/{recordId}/prescriptions", new { prescribedBy = "BS An", diagnosis = "Viem hong", items = Array.Empty<object>() }),
            (HttpMethod.Post, $"/api/tenants/{tenantId}/clinical-records/{recordId}/attachments", $"/api/tenants/{tenantId}/clinical-records/{recordId}/attachments", new { fileName = "xquang.pdf", contentType = "application/pdf", fileSizeBytes = 1024, storageKey = "records/1.pdf", uploadedBy = "BS An" })
        };

        foreach (var (method, gatewayPath, expectedPath, body) in cases)
        {
            using var request = BuildAuthorizedClinicRequest(method, gatewayPath, tenantId, "corr-emr-e2e", body);
            using var response = await fixture.Client.SendAsync(request);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var captured = fixture.Downstream.Requests.Last();
            Assert.Equal(method, captured.Method);
            Assert.Equal("customer-service", captured.Host);
            Assert.Equal(expectedPath, captured.PathAndQuery);
            AssertForwardedSecurityHeaders(captured, tenantId, "corr-emr-e2e");
        }

        Assert.Equal(7, fixture.Downstream.Requests.Count);
    }

    [Fact]
    public async Task ClinicBillingRoutes_ValidClinicAdmin_ForwardsAll8RoutesAndHeaders()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        var paymentId = Guid.NewGuid();

        var cases = new (HttpMethod Method, string GatewayPath, string ExpectedDownstreamPath, object? Body)[]
        {
            (HttpMethod.Get, $"/api/tenants/{tenantId}/clinic-billing/invoices?status=pending&search=INV&limit=20", $"/api/tenants/{tenantId}/clinic-billing/invoices?status=pending&search=INV&limit=20", null),
            (HttpMethod.Get, $"/api/tenants/{tenantId}/clinic-billing/invoices/{invoiceId}", $"/api/tenants/{tenantId}/clinic-billing/invoices/{invoiceId}", null),
            (HttpMethod.Post, $"/api/tenants/{tenantId}/clinic-billing/invoices", $"/api/tenants/{tenantId}/clinic-billing/invoices", new { patientName = "Tran Van B", discountVnd = 0, lineItems = Array.Empty<object>() }),
            (HttpMethod.Get, $"/api/tenants/{tenantId}/clinic-billing/payments?status=matched&limit=15", $"/api/tenants/{tenantId}/clinic-billing/payments?status=matched&limit=15", null),
            (HttpMethod.Post, $"/api/tenants/{tenantId}/clinic-billing/invoices/{invoiceId}/payments", $"/api/tenants/{tenantId}/clinic-billing/invoices/{invoiceId}/payments", new { method = "VietQR", amountVnd = 500000 }),
            (HttpMethod.Post, $"/api/tenants/{tenantId}/clinic-billing/payments/{paymentId}/refund-requests", $"/api/tenants/{tenantId}/clinic-billing/payments/{paymentId}/refund-requests", new { reason = "Khach doi lich" }),
            (HttpMethod.Post, $"/api/tenants/{tenantId}/clinic-billing/payments/{paymentId}/refund-complete", $"/api/tenants/{tenantId}/clinic-billing/payments/{paymentId}/refund-complete", new { auditReason = "Da hoan tien" }),
            (HttpMethod.Get, $"/api/tenants/{tenantId}/clinic-billing/revenue?range=30d", $"/api/tenants/{tenantId}/clinic-billing/revenue?range=30d", null)
        };

        foreach (var (method, gatewayPath, expectedPath, body) in cases)
        {
            using var request = BuildAuthorizedClinicRequest(method, gatewayPath, tenantId, "corr-billing-e2e", body);
            using var response = await fixture.Client.SendAsync(request);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var captured = fixture.Downstream.Requests.Last();
            Assert.Equal(method, captured.Method);
            Assert.Equal("billing-service", captured.Host);
            Assert.Equal(expectedPath, captured.PathAndQuery);
            AssertForwardedSecurityHeaders(captured, tenantId, "corr-billing-e2e");
        }

        Assert.Equal(8, fixture.Downstream.Requests.Count);
    }

    [Fact]
    public async Task DashboardOverviewRoute_ValidClinicAdminJwtWithoutHeaders_ForwardsToReportService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var token = BuildUnsignedJwt(tenantId, RoleNames.ClinicAdmin);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/dashboard/overview");
        request.Headers.Add("Authorization", $"Bearer {token}");
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-dashboard-e2e");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var captured = Assert.Single(fixture.Downstream.Requests);
        Assert.Equal(HttpMethod.Get, captured.Method);
        Assert.Equal("report-service", captured.Host);
        Assert.Equal($"/api/tenants/{tenantId}/dashboard/overview", captured.PathAndQuery);
        Assert.Equal($"Bearer {token}", captured.Authorization);
        Assert.Equal(tenantId.ToString("D"), captured.TenantId);
        Assert.Equal("corr-dashboard-e2e", captured.CorrelationId);
    }

    [Fact]
    public async Task SystemSettingsRoutes_ValidClinicAdmin_ForwardsGetAndPutToTenantService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();

        using (var getRequest = BuildAuthorizedClinicRequest(HttpMethod.Get, $"/api/tenants/{tenantId}/system-settings", tenantId, "corr-settings-get-e2e"))
        using (var getResponse = await fixture.Client.SendAsync(getRequest))
        {
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
            var captured = fixture.Downstream.Requests.Last();
            Assert.Equal(HttpMethod.Get, captured.Method);
            Assert.Equal("tenant-service", captured.Host);
            Assert.Equal($"/api/tenants/{tenantId}/system-settings", captured.PathAndQuery);
            AssertForwardedSecurityHeaders(captured, tenantId, "corr-settings-get-e2e");
        }

        var payload = Wave2GatewayServiceClientsTests.BuildSampleSystemSettingsRequest();
        using (var putRequest = BuildAuthorizedClinicRequest(HttpMethod.Put, $"/api/tenants/{tenantId}/system-settings", tenantId, "corr-settings-put-e2e", payload))
        using (var putResponse = await fixture.Client.SendAsync(putRequest))
        {
            Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);
            var captured = fixture.Downstream.Requests.Last();
            Assert.Equal(HttpMethod.Put, captured.Method);
            Assert.Equal("tenant-service", captured.Host);
            Assert.Equal($"/api/tenants/{tenantId}/system-settings", captured.PathAndQuery);
            AssertForwardedSecurityHeaders(captured, tenantId, "corr-settings-put-e2e");
            Assert.Contains("Cap nhat gio lam viec", captured.Body);
        }

        Assert.Equal(2, fixture.Downstream.Requests.Count);
    }

    private static HttpRequestMessage BuildAuthorizedClinicRequest(
        HttpMethod method,
        string path,
        Guid tenantId,
        string correlationId,
        object? body = null)
    {
        var token = BuildUnsignedJwt(tenantId, RoleNames.ClinicAdmin);
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add("Authorization", $"Bearer {token}");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, correlationId);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    private static void AssertForwardedSecurityHeaders(CapturedDownstreamRequest captured, Guid tenantId, string correlationId)
    {
        Assert.StartsWith("Bearer ", captured.Authorization);
        Assert.Equal(tenantId.ToString("D"), captured.TenantId);
        Assert.Equal(RoleNames.ClinicAdmin, captured.ClinicRole);
        Assert.Equal(correlationId, captured.CorrelationId);
    }

    private static string BuildUnsignedJwt(Guid tenantId, string role)
    {
        static string ToBase64Url(string json) =>
            Convert.ToBase64String(Encoding.UTF8.GetBytes(json))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

        var header = ToBase64Url("""{"alg":"none","typ":"JWT"}""");
        var payload = ToBase64Url(JsonSerializer.Serialize(new
        {
            sub = Guid.NewGuid().ToString("D"),
            tenant_id = tenantId.ToString("D"),
            role
        }));

        return $"{header}.{payload}.";
    }

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();

        var downstream = new RecordingDownstreamHandler();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddTransient<GatewayForwardingHeadersHandler>();
        builder.Services.AddApiGatewayApplication();

        builder.Services.AddHttpClient<ICustomerServiceClient, CustomerServiceClient>(client =>
        {
            client.BaseAddress = new Uri("http://customer-service");
        })
        .AddHttpMessageHandler<GatewayForwardingHeadersHandler>()
        .ConfigurePrimaryHttpMessageHandler(() => downstream);

        builder.Services.AddHttpClient<IBillingServiceClient, BillingServiceClient>(client =>
        {
            client.BaseAddress = new Uri("http://billing-service");
        })
        .AddHttpMessageHandler<GatewayForwardingHeadersHandler>()
        .ConfigurePrimaryHttpMessageHandler(() => downstream);

        builder.Services.AddHttpClient<IReportServiceClient, ReportServiceClient>(client =>
        {
            client.BaseAddress = new Uri("http://report-service");
        })
        .AddHttpMessageHandler<GatewayForwardingHeadersHandler>()
        .ConfigurePrimaryHttpMessageHandler(() => downstream);

        builder.Services.AddHttpClient<ITenantServiceClient, TenantServiceClient>(client =>
        {
            client.BaseAddress = new Uri("http://tenant-service");
        })
        .AddHttpMessageHandler<GatewayForwardingHeadersHandler>()
        .ConfigurePrimaryHttpMessageHandler(() => downstream);

        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.UseAuthorization();
        app.MapCustomerGatewayEndpoints();
        app.MapClinicBillingGatewayEndpoints();
        app.MapReportGatewayEndpoints();
        app.MapTenantEndpoints();

        await app.StartAsync();

        return new GatewayFixture(app, app.GetTestClient(), downstream);
    }

    private sealed record CapturedDownstreamRequest(
        HttpMethod Method,
        string Host,
        string PathAndQuery,
        string? Authorization,
        string? TenantId,
        string? ClinicRole,
        string? OwnerRole,
        string? CorrelationId,
        string? Body);

    private sealed class RecordingDownstreamHandler : HttpMessageHandler
    {
        public List<CapturedDownstreamRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            Requests.Add(new CapturedDownstreamRequest(
                request.Method,
                request.RequestUri!.Host,
                request.RequestUri.PathAndQuery,
                request.Headers.TryGetValues("Authorization", out var auth) ? auth.FirstOrDefault() : null,
                request.Headers.TryGetValues("X-Tenant-Id", out var tenant) ? tenant.FirstOrDefault() : null,
                request.Headers.TryGetValues("X-Clinic-Role", out var clinicRole) ? clinicRole.FirstOrDefault() : null,
                request.Headers.TryGetValues("X-Owner-Role", out var ownerRole) ? ownerRole.FirstOrDefault() : null,
                request.Headers.TryGetValues("X-Correlation-Id", out var corr) ? corr.FirstOrDefault() : null,
                body));

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { ok = true })
            };
        }
    }

    private sealed record GatewayFixture(
        WebApplication App,
        HttpClient Client,
        RecordingDownstreamHandler Downstream) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
