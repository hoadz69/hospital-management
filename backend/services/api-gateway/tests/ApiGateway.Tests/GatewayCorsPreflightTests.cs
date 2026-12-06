using System.Net;
using System.Net.Http.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Api.Middleware;
using ApiGateway.Application.Catalog;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Kiểm tra CORS preflight (OPTIONS) và miễn trừ TenantContext/AuthRbac middleware tại API Gateway.
/// </summary>
public sealed class GatewayCorsPreflightTests
{
    [Theory]
    [InlineData("http://localhost:5173")]
    [InlineData("http://localhost:5174")]
    [InlineData("http://localhost:5175")]
    [InlineData("http://127.0.0.1:5173")]
    [InlineData("http://127.0.0.1:5174")]
    [InlineData("http://127.0.0.1:5175")]
    public async Task PreflightOptions_TenantScopedRoute_FromAllowedDevOrigins_ReturnsNoContentWithCorsHeaders(
        string origin)
    {
        await using var fixture = await CreateGatewayFixtureAsync(Environments.Production);
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Options, $"/api/tenants/{tenantId}/catalog/services");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        request.Headers.Add("Access-Control-Request-Headers", "X-Tenant-Id, X-Clinic-Role, Authorization");

        using var response = await fixture.Client.SendAsync(request);

        Assert.True(
            response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.OK,
            $"Expected 204/200 for CORS preflight, got {(int)response.StatusCode}.");
        Assert.Equal(origin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.True(response.Headers.Contains("Access-Control-Allow-Methods"));
        Assert.True(response.Headers.Contains("Access-Control-Allow-Headers"));
        Assert.Equal(0, fixture.CatalogClient.InvocationCount);
    }

    [Fact]
    public async Task PreflightOptions_NullOriginInDevelopment_ReturnsNoContentWithNullAllowedOrigin()
    {
        await using var fixture = await CreateGatewayFixtureAsync(Environments.Development);
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Options, $"/api/tenants/{tenantId}/catalog/services");
        request.Headers.Add("Origin", "null");
        request.Headers.Add("Access-Control-Request-Method", "GET");
        request.Headers.Add("Access-Control-Request-Headers", "X-Tenant-Id, X-Clinic-Role");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("null", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal(0, fixture.CatalogClient.InvocationCount);
    }

    [Fact]
    public async Task PreflightOptions_NullOriginInProduction_WhenConfigEnabled_ReturnsAllowOriginNull()
    {
        await using var fixture = await CreateGatewayFixtureAsync(
            Environments.Production,
            new Dictionary<string, string?> { ["Cors:AllowNullOrigin"] = "true" });
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Options, $"/api/tenants/{tenantId}/catalog/services");
        request.Headers.Add("Origin", "null");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("null", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task PreflightOptions_NullOriginInProduction_WhenNotEnabled_OmitsAllowOriginHeader()
    {
        await using var fixture = await CreateGatewayFixtureAsync(Environments.Production);
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Options, $"/api/tenants/{tenantId}/catalog/services");
        request.Headers.Add("Origin", "null");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task PreflightOptions_DisallowedOrigin_OmitsAllowOriginHeader()
    {
        await using var fixture = await CreateGatewayFixtureAsync(Environments.Development);
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Options, $"/api/tenants/{tenantId}/catalog/services");
        request.Headers.Add("Origin", "https://evil.example.com");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task PreflightOptions_ConfiguredAllowedOrigins_AllowsCustomOrigin()
    {
        await using var fixture = await CreateGatewayFixtureAsync(
            Environments.Production,
            new Dictionary<string, string?>
            {
                ["Cors:AllowedOrigins:0"] = "https://clinic-portal.example.com"
            });
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Options, $"/api/tenants/{tenantId}/catalog/services");
        request.Headers.Add("Origin", "https://clinic-portal.example.com");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(
            "https://clinic-portal.example.com",
            Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task OptionsRequest_WithoutCorsShortCircuit_PassesThroughTenantAndAuthRbacMiddlewareWithout400Or403()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddAuthorization();

        await using var app = builder.Build();
        var nextInvoked = false;

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.UseAuthorization();
        app.MapMethods("/api/tenants/{tenantId:guid}/catalog/services", ["OPTIONS", "GET"], () =>
        {
            nextInvoked = true;
            return Results.NoContent();
        })
        .RequireTenantContext()
        .RequireRole(RoleNames.ClinicAdmin);

        await app.StartAsync();
        using var client = app.GetTestClient();

        using var optionsRequest = new HttpRequestMessage(
            HttpMethod.Options,
            $"/api/tenants/{Guid.NewGuid()}/catalog/services");
        using var optionsResponse = await client.SendAsync(optionsRequest);

        Assert.Equal(HttpStatusCode.NoContent, optionsResponse.StatusCode);
        Assert.True(nextInvoked);

        // Xác nhận GET thiếu tenant context vẫn bị TenantContextMiddleware chặn với 400.
        using var getRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tenants/{Guid.NewGuid()}/catalog/services");
        using var getResponse = await client.SendAsync(getRequest);

        Assert.Equal(HttpStatusCode.BadRequest, getResponse.StatusCode);
    }

    [Fact]
    public async Task GetTenantScopedRoute_WithAllowedOriginAndTenantHeaders_IncludesCorsHeader()
    {
        await using var fixture = await CreateGatewayFixtureAsync(Environments.Development);
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/catalog/services");
        request.Headers.Add("Origin", "http://localhost:5174");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            "http://localhost:5174",
            Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal(1, fixture.CatalogClient.InvocationCount);
    }

    private static async Task<GatewayCorsFixture> CreateGatewayFixtureAsync(
        string environmentName,
        IReadOnlyDictionary<string, string?>? configOverrides = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environmentName
        });
        builder.WebHost.UseTestServer();
        if (configOverrides is not null)
        {
            builder.Configuration.AddInMemoryCollection(configOverrides);
        }

        var catalogClient = new StubCatalogServiceClient();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(catalogClient);
        builder.Services.AddSingleton<ICatalogServiceClient>(provider =>
            provider.GetRequiredService<StubCatalogServiceClient>());
        Program.ConfigureGatewayCors(builder.Services, builder.Configuration, builder.Environment);
        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseCors(Program.GatewayBrowserCorsPolicyName);
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.UseAuthorization();
        app.MapCatalogGatewayEndpoints();

        await app.StartAsync();
        return new GatewayCorsFixture(app, app.GetTestClient(), catalogClient);
    }

    private sealed class StubCatalogServiceClient : ICatalogServiceClient
    {
        public int InvocationCount { get; private set; }

        public Task<HttpResponseMessage> ListServicesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { tenantId })
            });
        }

        public Task<HttpResponseMessage> GetServiceAsync(Guid tenantId, Guid serviceId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> CreateServiceAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> UpdateServiceAsync(Guid tenantId, Guid serviceId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> ListStaffAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> GetStaffAsync(Guid tenantId, Guid staffId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> CreateStaffAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> UpdateStaffAsync(Guid tenantId, Guid staffId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> UpdateStaffScheduleAsync(Guid tenantId, Guid staffId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }

    private sealed record GatewayCorsFixture(
        WebApplication App,
        HttpClient Client,
        StubCatalogServiceClient CatalogClient) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
