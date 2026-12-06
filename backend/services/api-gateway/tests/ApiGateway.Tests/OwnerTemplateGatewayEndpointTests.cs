using System.Net;
using System.Net.Http.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Templates;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Templates;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Test HTTP boundary cho Gateway Owner Admin template apply route.
/// </summary>
public sealed class OwnerTemplateGatewayEndpointTests
{
    [Fact]
    public async Task OwnerApplyTemplateRoute_ValidOwnerRole_ForwardsToTemplateService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{tenantId}/template/apply")
        {
            Content = JsonContent.Create(new OwnerApplyTemplateRequest(
                "dental",
                "full",
                "Khoi tao onboarding",
                "owner@clinic.local"))
        };
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-owner-template");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(1, fixture.TemplateClient.InvocationCount);
        Assert.Equal(tenantId, fixture.TemplateClient.LastTenantId);
        Assert.Equal(RoleNames.OwnerSuperAdmin, fixture.TemplateClient.LastOwnerRole);
        Assert.Equal("corr-owner-template", fixture.TemplateClient.LastCorrelationId);
    }

    [Fact]
    public async Task OwnerApplyTemplateRoute_MissingOwnerRole_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.PostAsJsonAsync(
            $"/api/owner/tenants/{tenantId}/template/apply",
            new OwnerApplyTemplateRequest(
                "dental",
                "full",
                "Khoi tao onboarding",
                "owner@clinic.local"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.TemplateClient.InvocationCount);
    }

    [Fact]
    public async Task ListTemplatesRoute_ForwardsToTemplateService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/templates/");
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-template-list");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TemplateListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Single(body.Items);
        Assert.Equal("dental", body.Items[0].TemplateKey);
        Assert.Equal("ListTemplates", fixture.TemplateClient.LastOperation);
        Assert.Equal("corr-template-list", fixture.TemplateClient.LastCorrelationId);
    }

    [Fact]
    public async Task TenantTemplateRegistryRoute_ValidClinicTenantHeader_ForwardsToTemplateService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/template/registry");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-tenant-template-list");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TemplateListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Single(body.Items);
        Assert.Equal("dental", body.Items[0].TemplateKey);
        Assert.Equal("ListTemplates", fixture.TemplateClient.LastOperation);
        Assert.Null(fixture.TemplateClient.LastTenantId);
        Assert.Equal("corr-tenant-template-list", fixture.TemplateClient.LastCorrelationId);
    }

    [Fact]
    public async Task TenantTemplateRegistryRoute_WrongClinicRole_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/template/registry");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(fixture.TemplateClient.LastOperation);
    }

    [Fact]
    public async Task ApplyTemplateRoute_ValidTenantHeader_ForwardsToTemplateService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/template/apply")
        {
            Content = JsonContent.Create(new ApplyTemplateRequest("dental", "style-only", "clinic-admin"))
        };
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-template-apply");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ApplyTemplate", fixture.TemplateClient.LastOperation);
        Assert.Equal(tenantId, fixture.TemplateClient.LastTenantId);
        Assert.Equal("corr-template-apply", fixture.TemplateClient.LastCorrelationId);
    }

    [Fact]
    public async Task ApplyTemplateRoute_TenantHeaderMismatch_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{routeTenantId}/template/apply")
        {
            Content = JsonContent.Create(new ApplyTemplateRequest("dental", "style-only", "clinic-admin"))
        };
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(fixture.TemplateClient.LastOperation);
    }

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        var templateClient = new RecordingTemplateServiceClient();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(templateClient);
        builder.Services.AddSingleton<ITemplateServiceClient>(provider =>
            provider.GetRequiredService<RecordingTemplateServiceClient>());
        var app = builder.Build();

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapPhase4ContractEndpoints();

        await app.StartAsync();

        return new GatewayFixture(app, app.GetTestClient(), templateClient);
    }

    private sealed class RecordingTemplateServiceClient : ITemplateServiceClient
    {
        public int InvocationCount { get; private set; }
        public Guid? LastTenantId { get; private set; }
        public string? LastOwnerRole { get; private set; }
        public string? LastCorrelationId { get; private set; }
        public string? LastOperation { get; private set; }

        public Task<HttpResponseMessage> ListOwnerTemplatesAsync(
            string? search,
            string? specialty,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("OwnerTemplateGatewayEndpointTests does not invoke ListOwnerTemplatesAsync.");

        public Task<HttpResponseMessage> ListTemplatesAsync(string? correlationId, CancellationToken cancellationToken)
        {
            LastOperation = "ListTemplates";
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TemplateListResponse([
                    new TemplateSummaryResponse(
                        "dental",
                        "Dental",
                        "Dental clinic",
                        "/templates/dental.webp",
                        ["full", "style-only"])
                ]))
            });
        }

        public Task<HttpResponseMessage> GetTemplateAsync(
            string templateKey,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastOperation = "GetTemplate";
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TemplateDetailResponse(
                    templateKey,
                    "Dental",
                    "Dental clinic",
                    "Dental clinic",
                    "/templates/dental.webp",
                    ["full", "style-only"],
                    ["heroSlider"],
                    new Dictionary<string, string>()))
            });
        }

        public Task<HttpResponseMessage> ApplyTemplateAsOwnerAsync(
            Guid tenantId,
            OwnerApplyTemplateRequest request,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;
            LastOperation = "ApplyTemplateAsOwner";

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = JsonContent.Create(new TemplateApplyResponse(
                    tenantId,
                    request.TemplateKey,
                    request.Mode,
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
                    request.RequestedBy,
                    "accepted-owner-stub"))
            });
        }

        public Task<HttpResponseMessage> ApplyTemplateAsync(
            Guid tenantId,
            ApplyTemplateRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastOperation = "ApplyTemplate";
            LastTenantId = tenantId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TemplateApplyResponse(
                    tenantId,
                    request.TemplateKey,
                    request.Mode,
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
                    request.RequestedBy,
                    "applied"))
            });
        }

        public Task<HttpResponseMessage> GetActiveTemplateAsync(
            Guid tenantId,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastOperation = "GetActiveTemplate";
            LastTenantId = tenantId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ActiveTemplateResponse(
                    tenantId,
                    "dental",
                    "style-only",
                    new DateTimeOffset(2026, 5, 21, 9, 0, 0, TimeSpan.Zero)))
            });
        }

        public Task<HttpResponseMessage> PreviewDiffAsync(
            Guid tenantId,
            ApplyTemplateRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastOperation = "PreviewDiff";
            LastTenantId = tenantId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TemplateDiffResponse(
                    tenantId,
                    request.TemplateKey,
                    request.Mode,
                    ["heroSlider"]))
            });
        }
    }

    private sealed record GatewayFixture(
        WebApplication App,
        HttpClient Client,
        RecordingTemplateServiceClient TemplateClient) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
