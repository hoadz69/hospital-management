using System.Net;
using System.Net.Http.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Templates;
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

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var templateClient = new RecordingTemplateServiceClient();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(templateClient);
        builder.Services.AddSingleton<ITemplateServiceClient>(provider =>
            provider.GetRequiredService<RecordingTemplateServiceClient>());
        var app = builder.Build();

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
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
