using System.Net;
using System.Net.Http.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Tenants;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Test HTTP boundary cho Gateway Owner Admin onboarding operation-intent routes.
/// </summary>
public sealed class OwnerTenantOnboardingGatewayEndpointTests
{
    [Fact]
    public async Task TemplateApplyRoute_ValidOwnerRole_ForwardsToTenantService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{tenantId}/onboarding/template-apply-requests")
        {
            Content = JsonContent.Create(new TenantOnboardingOperationRequest(
                "modern-clinic",
                null,
                null,
                null,
                "Ap dung template",
                "owner@clinic.local"))
        };
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-owner-onboarding");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(1, fixture.OnboardingClient.OperationInvocationCount);
        Assert.Equal("template-apply", fixture.OnboardingClient.LastOperationType);
        Assert.Equal(RoleNames.OwnerSuperAdmin, fixture.OnboardingClient.LastOwnerRole);
        Assert.Equal("corr-owner-onboarding", fixture.OnboardingClient.LastCorrelationId);
    }

    [Fact]
    public async Task AdminInviteRoute_MissingOwnerRole_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.PostAsJsonAsync(
            $"/api/owner/tenants/{tenantId}/onboarding/admin-invite-requests",
            new TenantOnboardingOperationRequest(
                null,
                null,
                null,
                "admin@clinic.local",
                "Moi Clinic Admin dau tien",
                "owner@clinic.local"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.OnboardingClient.OperationInvocationCount);
    }

    [Fact]
    public async Task OperationListRoute_ValidOwnerRole_ForwardsToTenantService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/onboarding/operation-requests");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, fixture.OnboardingClient.OperationListInvocationCount);
        Assert.Equal(tenantId, fixture.OnboardingClient.LastOperationListTenantId);
        Assert.Equal(RoleNames.OwnerSuperAdmin, fixture.OnboardingClient.LastOwnerRole);
    }

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        var onboardingClient = new RecordingOwnerTenantOnboardingServiceClient();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(onboardingClient);
        builder.Services.AddSingleton<IOwnerTenantOnboardingServiceClient>(provider =>
            provider.GetRequiredService<RecordingOwnerTenantOnboardingServiceClient>());
        var app = builder.Build();

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.MapOwnerTenantOnboardingGatewayEndpoints();

        await app.StartAsync();

        return new GatewayFixture(app, app.GetTestClient(), onboardingClient);
    }

    private sealed class RecordingOwnerTenantOnboardingServiceClient : IOwnerTenantOnboardingServiceClient
    {
        public int OperationInvocationCount { get; private set; }
        public int OperationListInvocationCount { get; private set; }
        public string? LastOwnerRole { get; private set; }
        public string? LastCorrelationId { get; private set; }
        public string? LastOperationType { get; private set; }
        public Guid? LastOperationListTenantId { get; private set; }

        public Task<HttpResponseMessage> CreateOnboardingOperationAsync(
            Guid tenantId,
            string operationType,
            TenantOnboardingOperationRequest request,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            OperationInvocationCount++;
            LastOperationType = operationType;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = JsonContent.Create(new TenantOnboardingOperationResponse(
                    Guid.NewGuid(),
                    tenantId,
                    operationType,
                    "queued",
                    request.TemplateId,
                    request.LogoFileName,
                    request.CustomDomainName,
                    request.InviteEmail,
                    request.RequestedBy,
                    request.Reason,
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero)))
            });
        }

        public Task<HttpResponseMessage> ListOnboardingOperationsAsync(
            Guid tenantId,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            OperationListInvocationCount++;
            LastOperationListTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantOnboardingOperationListResponse(
                    tenantId,
                    [
                        new TenantOnboardingOperationResponse(
                            Guid.NewGuid(),
                            tenantId,
                            "admin-invite",
                            "queued",
                            null,
                            null,
                            null,
                            "admin@clinic.local",
                            "owner@clinic.local",
                            "Moi Clinic Admin",
                            new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero))
                    ]))
            });
        }
    }

    private sealed record GatewayFixture(
        WebApplication App,
        HttpClient Client,
        RecordingOwnerTenantOnboardingServiceClient OnboardingClient) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
