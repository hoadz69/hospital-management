using System.Net;
using System.Net.Http.Json;
using BillingService.Api.Endpoints;
using BillingService.Application;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Billing;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BillingService.Tests;

/// <summary>
/// HTTP boundary tests cho Billing Service Owner Admin read-only contract.
/// </summary>
public sealed class TenantBillingEndpointTests
{
    /// <summary>
    /// Xác nhận request Owner hợp lệ đọc được billing snapshot và không cần tenant context.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_ValidOwnerRole_ReturnsBillingSnapshot()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-billing");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal("contract-stub", body.Source);
    }

    /// <summary>
    /// Xác nhận thiếu Owner role bị chặn trước khi trả dữ liệu billing cross-tenant.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_MissingOwnerRole_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/owner/tenants/{tenantId}/billing");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>
    /// Xác nhận tenant id sai định dạng trả validation 400 thay vì rơi sang not found mơ hồ.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_MalformedTenantId_ReturnsBadRequest()
    {
        await using var fixture = await CreateFixtureAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/owner/tenants/not-a-guid/billing");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<BillingFixture> CreateFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddBillingServiceApplication();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        var app = builder.Build();

        app.UseRouting();
        app.MapTenantBillingEndpoints();

        await app.StartAsync();

        return new BillingFixture(app, app.GetTestClient());
    }

    private sealed record BillingFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
