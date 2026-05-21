using System.Net;
using ApiGateway.Infrastructure.Tenants;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Unit test cho HTTP client forward onboarding operation-intent tu Gateway sang Tenant Service.
/// </summary>
public sealed class OwnerTenantOnboardingServiceClientTests
{
    [Fact]
    public async Task CreateOnboardingOperationAsync_ForwardsBodyOwnerHeaderAndPath()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var request = new TenantOnboardingOperationRequest(
            null,
            null,
            "demo.clinic.local",
            null,
            "Dang ky custom domain",
            "owner@clinic.local");

        using var response = await client.CreateOnboardingOperationAsync(
            tenantId,
            "custom-domain",
            request,
            RoleNames.OwnerSuperAdmin,
            "corr-onboarding",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal(
            $"/api/owner/tenants/{tenantId}/onboarding/custom-domain-requests",
            handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(RoleNames.OwnerSuperAdmin, handler.Request.Headers.GetValues("X-Owner-Role").Single());
        Assert.Equal("corr-onboarding", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
        Assert.NotNull(handler.Request.Content);
    }

    [Fact]
    public async Task ListOnboardingOperationsAsync_ForwardsOwnerHeaderAndPath()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.ListOnboardingOperationsAsync(
            tenantId,
            RoleNames.OwnerSuperAdmin,
            "corr-onboarding",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal(
            $"/api/owner/tenants/{tenantId}/onboarding/operation-requests",
            handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(RoleNames.OwnerSuperAdmin, handler.Request.Headers.GetValues("X-Owner-Role").Single());
        Assert.Equal("corr-onboarding", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    private static TenantServiceClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://tenant-service")
        };

        return new TenantServiceClient(httpClient);
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
