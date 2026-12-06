using System.Net;
using System.Net.Http.Json;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TenantService.Api.Endpoints;
using TenantService.Application;
using TenantService.Application.Onboarding;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// HTTP boundary tests cho Tenant Service Owner Admin onboarding operation-intent routes.
/// </summary>
public sealed class TenantOnboardingOperationEndpointTests
{
    [Fact]
    public async Task CreateTemplateApplyRequest_ValidOwnerRole_ReturnsAcceptedOperation()
    {
        await using var fixture = await CreateFixtureAsync();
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

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantOnboardingOperationResponse>();

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal("template-apply", body.OperationType);
        Assert.Equal("queued", body.Status);
    }

    [Fact]
    public async Task CreateLogoUploadRequest_MissingLogoFileName_ReturnsBadRequest()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{tenantId}/onboarding/logo-upload-requests")
        {
            Content = JsonContent.Create(new TenantOnboardingOperationRequest(
                null,
                "",
                null,
                null,
                "Nap logo phong kham",
                "owner@clinic.local"))
        };
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateAdminInviteRequest_MissingOwnerRole_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync();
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
    }

    [Fact]
    public async Task ListOperationRequests_ValidOwnerRole_ReturnsTenantOperations()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var createRequest = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{tenantId}/onboarding/custom-domain-requests")
        {
            Content = JsonContent.Create(new TenantOnboardingOperationRequest(
                null,
                null,
                "demo.clinic.local",
                null,
                "Dang ky domain onboarding",
                "owner@clinic.local"))
        };
        createRequest.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        using var _ = await fixture.Client.SendAsync(createRequest);

        using var listRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/onboarding/operation-requests");
        listRequest.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        using var response = await fixture.Client.SendAsync(listRequest);
        var body = await response.Content.ReadFromJsonAsync<TenantOnboardingOperationListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Single(body.Items);
    }

    private static async Task<TenantOnboardingFixture> CreateFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Staging" });
        builder.WebHost.UseTestServer();
        builder.Services.AddTenantServiceApplication();
        builder.Services.AddSingleton<ITenantOnboardingOperationRepository>(
            new StubTenantOnboardingOperationRepository());
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        var app = builder.Build();

        app.UseRouting();
        app.MapTenantOnboardingOperationEndpoints();

        await app.StartAsync();

        return new TenantOnboardingFixture(app, app.GetTestClient());
    }

    private sealed record TenantOnboardingFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }

    private sealed class StubTenantOnboardingOperationRepository : ITenantOnboardingOperationRepository
    {
        private readonly List<TenantOnboardingOperationResponse> _items = [];

        public Task<TenantOnboardingOperationResponse> CreateAsync(
            TenantOnboardingOperationCreateModel operation,
            CancellationToken cancellationToken)
        {
            var response = new TenantOnboardingOperationResponse(
                Guid.NewGuid(),
                operation.TenantId,
                operation.OperationType,
                "queued",
                operation.TemplateId,
                operation.LogoFileName,
                operation.CustomDomainName,
                operation.InviteEmail,
                operation.RequestedBy,
                operation.Reason,
                new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero));
            _items.Add(response);
            return Task.FromResult(response);
        }

        public Task<IReadOnlyCollection<TenantOnboardingOperationResponse>> ListAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TenantOnboardingOperationResponse>>(
                _items.Where(item => item.TenantId == tenantId).ToList());
        }

        public Task<TenantOnboardingTemplateApplyWorkItem?> ClaimNextTemplateApplyAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Endpoint tests do not process template apply worker items.");
        }

        public Task<TenantOnboardingCustomDomainWorkItem?> ClaimNextCustomDomainAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Endpoint tests do not process custom-domain worker items.");
        }

        public Task<TenantOnboardingLogoMetadataWorkItem?> ClaimNextLogoUploadAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Endpoint tests do not process logo-upload worker items.");
        }

        public Task<TenantOnboardingAdminInviteWorkItem?> ClaimNextAdminInviteAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Endpoint tests do not process admin-invite worker items.");
        }

        public Task MarkCompletedAsync(Guid operationId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Endpoint tests do not complete worker items.");
        }

        public Task MarkFailedAsync(
            Guid operationId,
            string errorCode,
            string errorMessage,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Endpoint tests do not fail worker items.");
        }
    }
}
