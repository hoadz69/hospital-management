using System.Net;
using System.Net.Http.Json;
using ClinicSaaS.Contracts.Identity;
using IdentityService.Api.Endpoints;
using IdentityService.Application;
using IdentityService.Application.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// HTTP boundary tests cho Clinic Admin login provider-free trong Identity Service.
/// </summary>
public sealed class ClinicAdminLoginEndpointTests
{
    [Fact]
    public async Task ClinicAdminLogin_ValidRequest_ReturnsOkPlaceholderRbac()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/identity/clinic-admin/login",
            new ClinicAdminLoginRequest(tenantId, "admin@clinic.local", "StrongPassword!2026"));
        var body = await response.Content.ReadFromJsonAsync<ClinicAdminLoginResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal("admin@clinic.local", body.Email);
        Assert.Equal("clinic.admin", body.Role);
        Assert.Equal("placeholder-rbac", body.AuthMode);
    }

    [Fact]
    public async Task ClinicAdminLogin_TokenIssuerEnabled_ReturnsJwtMetadata()
    {
        await using var fixture = await CreateFixtureAsync(tokenIssuerEnabled: true);

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/identity/clinic-admin/login",
            new ClinicAdminLoginRequest(Guid.NewGuid(), "admin@clinic.local", "StrongPassword!2026"));
        var body = await response.Content.ReadFromJsonAsync<ClinicAdminLoginResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("jwt-internal", body.AuthMode);
        Assert.Equal("signed.jwt.token", body.AccessToken);
        Assert.Equal("Bearer", body.TokenType);
        Assert.NotNull(body.ExpiresAtUtc);
        Assert.Equal("jwt-claims", body.ClaimsMode);
    }

    [Fact]
    public async Task ClinicAdminLogin_BlankPassword_ReturnsValidationProblem()
    {
        await using var fixture = await CreateFixtureAsync();

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/identity/clinic-admin/login",
            new ClinicAdminLoginRequest(Guid.NewGuid(), "admin@clinic.local", ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ClinicAdminLogin_InvalidCredentials_ReturnsBadRequest()
    {
        await using var fixture = await CreateFixtureAsync(returnInvalidCredentials: true);

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/identity/clinic-admin/login",
            new ClinicAdminLoginRequest(Guid.NewGuid(), "admin@clinic.local", "WrongPassword!2026"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<ClinicAdminLoginFixture> CreateFixtureAsync(
        bool returnInvalidCredentials = false,
        bool tokenIssuerEnabled = false)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddIdentityServiceApplication();
        builder.Services.AddSingleton<IClinicAdminLoginRepository>(
            new StubClinicAdminLoginRepository(returnInvalidCredentials));
        if (tokenIssuerEnabled)
        {
            builder.Services.AddSingleton<IClinicAdminTokenIssuer>(new StubClinicAdminTokenIssuer());
        }
        var app = builder.Build();

        app.UseRouting();
        app.MapClinicAdminLoginEndpoints();

        await app.StartAsync();

        return new ClinicAdminLoginFixture(app, app.GetTestClient());
    }

    private sealed record ClinicAdminLoginFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }

    private sealed class StubClinicAdminLoginRepository : IClinicAdminLoginRepository
    {
        private readonly bool _returnInvalidCredentials;

        public StubClinicAdminLoginRepository(bool returnInvalidCredentials)
        {
            _returnInvalidCredentials = returnInvalidCredentials;
        }

        public Task<ClinicAdminLoginResponse?> LoginAsync(
            ClinicAdminLoginModel model,
            CancellationToken cancellationToken)
        {
            if (_returnInvalidCredentials)
            {
                return Task.FromResult<ClinicAdminLoginResponse?>(null);
            }

            return Task.FromResult<ClinicAdminLoginResponse?>(new ClinicAdminLoginResponse(
                model.TenantId,
                Guid.Parse("22222222-2222-4222-8222-222222222222"),
                model.Email,
                "clinic.admin",
                "active",
                "read-model",
                "placeholder-rbac",
                AccessToken: null,
                TokenType: null,
                ExpiresAtUtc: null,
                ClaimsMode: "none"));
        }
    }

    private sealed class StubClinicAdminTokenIssuer : IClinicAdminTokenIssuer
    {
        public Task<ClinicAdminLoginToken?> IssueAsync(
            ClinicAdminLoginResponse login,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<ClinicAdminLoginToken?>(new ClinicAdminLoginToken(
                "signed.jwt.token",
                "Bearer",
                DateTimeOffset.UtcNow.AddMinutes(30),
                "jwt-claims"));
        }
    }
}
