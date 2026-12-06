using System.Net;
using System.Net.Http.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Identity;
using ClinicSaaS.Contracts.Identity;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Test HTTP boundary cho Gateway public Identity routes.
/// </summary>
public sealed class PublicIdentityGatewayEndpointTests
{
    [Fact]
    public async Task CompletePasswordSetup_ValidRequest_ForwardsToIdentityService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tokenId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/identity/password-setup/complete")
        {
            Content = JsonContent.Create(new CompletePasswordSetupRequest(
                tokenId,
                "raw-token-from-email",
                "StrongPassword!2026"))
        };
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-password-setup");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<CompletePasswordSetupResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, fixture.IdentityClient.CompleteInvocationCount);
        Assert.Equal("corr-password-setup", fixture.IdentityClient.LastCorrelationId);
        Assert.Equal(tokenId, fixture.IdentityClient.LastRequest?.TokenId);
        Assert.Equal("active", body?.Status);
    }

    [Fact]
    public async Task ClinicAdminLogin_ValidRequest_ForwardsToIdentityService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/identity/clinic-admin/login")
        {
            Content = JsonContent.Create(new ClinicAdminLoginRequest(
                tenantId,
                "admin@clinic.local",
                "StrongPassword!2026"))
        };
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-clinic-admin-login");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ClinicAdminLoginResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, fixture.IdentityClient.LoginInvocationCount);
        Assert.Equal("corr-clinic-admin-login", fixture.IdentityClient.LastLoginCorrelationId);
        Assert.Equal(tenantId, fixture.IdentityClient.LastLoginRequest?.TenantId);
        Assert.Equal("placeholder-rbac", body?.AuthMode);
    }

    [Fact]
    public async Task RefreshToken_ValidRequest_ForwardsToIdentityService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/identity/token/refresh")
        {
            Content = JsonContent.Create(new RefreshTokenRequest("refresh-token-value-1"))
        };
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-refresh-token");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<RefreshTokenResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, fixture.IdentityClient.RefreshInvocationCount);
        Assert.Equal("corr-refresh-token", fixture.IdentityClient.LastRefreshCorrelationId);
        Assert.Equal("refresh-token-value-1", fixture.IdentityClient.LastRefreshRequest?.RefreshToken);
        Assert.Equal("new-jwt-access", body?.AccessToken);
        Assert.Equal("new-refresh-token", body?.RefreshToken);
    }

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var identityClient = new RecordingIdentityServiceClient();
        builder.Services.AddSingleton(identityClient);
        builder.Services.AddSingleton<IIdentityServiceClient>(provider =>
            provider.GetRequiredService<RecordingIdentityServiceClient>());
        var app = builder.Build();

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.MapPublicIdentityGatewayEndpoints();

        await app.StartAsync();

        return new GatewayFixture(app, app.GetTestClient(), identityClient);
    }

    private sealed class RecordingIdentityServiceClient : IIdentityServiceClient
    {
        public int CompleteInvocationCount { get; private set; }
        public int LoginInvocationCount { get; private set; }
        public int RefreshInvocationCount { get; private set; }
        public string? LastCorrelationId { get; private set; }
        public string? LastLoginCorrelationId { get; private set; }
        public string? LastRefreshCorrelationId { get; private set; }
        public CompletePasswordSetupRequest? LastRequest { get; private set; }
        public ClinicAdminLoginRequest? LastLoginRequest { get; private set; }
        public RefreshTokenRequest? LastRefreshRequest { get; private set; }

        public Task<HttpResponseMessage> CompletePasswordSetupAsync(
            CompletePasswordSetupRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            CompleteInvocationCount++;
            LastRequest = request;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new CompletePasswordSetupResponse(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "active",
                    "read-model"))
            });
        }

        public Task<HttpResponseMessage> ClinicAdminLoginAsync(
            ClinicAdminLoginRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LoginInvocationCount++;
            LastLoginRequest = request;
            LastLoginCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ClinicAdminLoginResponse(
                    request.TenantId,
                    Guid.NewGuid(),
                    request.Email,
                    "clinic.admin",
                    "active",
                    "read-model",
                    "placeholder-rbac",
                    AccessToken: null,
                    TokenType: null,
                    ExpiresAtUtc: null,
                    ClaimsMode: "none"))
            });
        }

        public Task<HttpResponseMessage> PatientRegisterAsync(Guid tenantId, PatientRegisterRequest request, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> PatientLoginAsync(Guid tenantId, PatientLoginRequest request, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> PatientForgotPasswordAsync(Guid tenantId, PatientForgotPasswordRequest request, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> PatientVerifyOtpAsync(Guid tenantId, PatientVerifyOtpRequest request, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> RefreshTokenAsync(
            RefreshTokenRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            RefreshInvocationCount++;
            LastRefreshRequest = request;
            LastRefreshCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new RefreshTokenResponse(
                    "new-jwt-access",
                    "new-refresh-token",
                    "Bearer",
                    DateTimeOffset.UtcNow.AddMinutes(30),
                    DateTimeOffset.UtcNow.AddDays(14),
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "clinic_admin",
                    "clinic.admin",
                    "admin@clinic.local"))
            });
        }
    }

    private sealed record GatewayFixture(
        WebApplication App,
        HttpClient Client,
        RecordingIdentityServiceClient IdentityClient) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
