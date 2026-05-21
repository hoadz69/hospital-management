using System.Net;
using System.Net.Http.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Billing;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Test HTTP boundary cho gateway Owner Admin billing route.
/// </summary>
public sealed class OwnerBillingGatewayEndpointTests
{
    [Fact]
    public async Task TenantBillingRoute_ValidOwnerRole_ForwardsToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-owner-billing");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedBillingResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.BillingClient.InvocationCount);
        Assert.Equal(RoleNames.OwnerSuperAdmin, fixture.BillingClient.LastOwnerRole);
        Assert.Equal("corr-owner-billing", fixture.BillingClient.LastCorrelationId);
    }

    [Fact]
    public async Task TenantBillingRoute_MissingOwnerRole_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/owner/tenants/{tenantId}/billing");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.BillingClient.InvocationCount);
    }

    [Fact]
    public async Task TenantBillingRoute_MalformedTenantId_ReturnsBadRequestWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/owner/tenants/not-a-guid/billing");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, fixture.BillingClient.InvocationCount);
    }

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var billingClient = new RecordingBillingServiceClient();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(billingClient);
        builder.Services.AddSingleton<IBillingServiceClient>(provider =>
            provider.GetRequiredService<RecordingBillingServiceClient>());
        var app = builder.Build();

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.MapOwnerBillingGatewayEndpoints();

        await app.StartAsync();

        return new GatewayFixture(app, app.GetTestClient(), billingClient);
    }

    private sealed class RecordingBillingServiceClient : IBillingServiceClient
    {
        public int InvocationCount { get; private set; }
        public string? LastOwnerRole { get; private set; }
        public string? LastCorrelationId { get; private set; }

        public Task<HttpResponseMessage> GetTenantBillingAsync(
            Guid tenantId,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedBillingResponse(tenantId))
            });
        }
    }

    private sealed record ForwardedBillingResponse(Guid TenantId);

    private sealed record GatewayFixture(
        WebApplication App,
        HttpClient Client,
        RecordingBillingServiceClient BillingClient) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
