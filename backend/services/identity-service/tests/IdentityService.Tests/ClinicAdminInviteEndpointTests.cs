using System.Net;
using System.Net.Http.Json;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Identity;
using IdentityService.Api.Endpoints;
using IdentityService.Application;
using IdentityService.Application.Invites;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// HTTP boundary tests cho Owner Clinic Admin invite contract trong Identity Service.
/// </summary>
public sealed class ClinicAdminInviteEndpointTests
{
    [Fact]
    public async Task CreateClinicAdminInvite_ValidOwnerRole_ReturnsAcceptedPersistedInvite()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{tenantId}/identity/clinic-admin-invites")
        {
            Content = JsonContent.Create(new OwnerClinicAdminInviteRequest(
                "admin@clinic.local",
                "owner@clinic.local",
                "Moi Clinic Admin dau tien"))
        };
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<OwnerClinicAdminInviteResponse>();

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal("admin@clinic.local", body.Email);
        Assert.Equal("queued", body.Status);
        Assert.Equal("read-model", body.Source);
        Assert.NotEqual(Guid.Empty, body.ProvisionedUserId);
    }

    [Fact]
    public async Task CreateClinicAdminInvite_MissingOwnerRole_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.PostAsJsonAsync(
            $"/api/owner/tenants/{tenantId}/identity/clinic-admin-invites",
            new OwnerClinicAdminInviteRequest(
                "admin@clinic.local",
                "owner@clinic.local",
                "Moi Clinic Admin dau tien"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static async Task<IdentityInviteFixture> CreateFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddIdentityServiceApplication();
        builder.Services.AddSingleton<IClinicAdminInviteRepository, StubClinicAdminInviteRepository>();
        var app = builder.Build();

        app.UseRouting();
        app.MapClinicAdminInviteEndpoints();

        await app.StartAsync();

        return new IdentityInviteFixture(app, app.GetTestClient());
    }

    private sealed record IdentityInviteFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }

    private sealed class StubClinicAdminInviteRepository : IClinicAdminInviteRepository
    {
        public Task<OwnerClinicAdminInviteResponse> CreateAsync(
            ClinicAdminInviteCreateModel invite,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new OwnerClinicAdminInviteResponse(
                Guid.NewGuid(),
                invite.TenantId,
                invite.Email,
                "queued",
                invite.RequestedBy,
                invite.Reason,
                new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
                "read-model",
                Guid.Parse("99999999-1111-4222-8333-aaaaaaaaaaaa")));
        }
    }
}
