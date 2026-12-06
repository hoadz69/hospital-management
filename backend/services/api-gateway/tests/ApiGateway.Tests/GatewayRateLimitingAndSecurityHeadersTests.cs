using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using ApiGateway.Api.Endpoints;
using ApiGateway.Api.Middleware;
using ApiGateway.Api.Security;
using ApiGateway.Application.Booking;
using ApiGateway.Application.Catalog;
using ApiGateway.Application.Identity;
using ApiGateway.Application.WebsiteCms;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Identity;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Kiểm thử Rate Limiting (auth-strict / api-default / Testing bypass) và Security Headers trên API Gateway.
/// </summary>
public sealed class GatewayRateLimitingAndSecurityHeadersTests
{
    [Fact]
    public async Task SecurityHeaders_PresentOn200_404_AndOptionsResponses()
    {
        await using var fixture = await CreateGatewayFixtureAsync(Environments.Production);
        var tenantId = Guid.NewGuid();

        using var healthResponse = await fixture.Client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, healthResponse.StatusCode);
        AssertStandardSecurityHeaders(healthResponse, expectedFrameOptions: "DENY");

        using var notFoundResponse = await fixture.Client.GetAsync("/api/does-not-exist");
        Assert.Equal(HttpStatusCode.NotFound, notFoundResponse.StatusCode);
        AssertStandardSecurityHeaders(notFoundResponse, expectedFrameOptions: "DENY");

        using var preflightRequest = new HttpRequestMessage(
            HttpMethod.Options,
            $"/api/tenants/{tenantId}/catalog/services");
        preflightRequest.Headers.Add("Origin", "http://localhost:5174");
        preflightRequest.Headers.Add("Access-Control-Request-Method", "GET");
        preflightRequest.Headers.Add("Access-Control-Request-Headers", "X-Tenant-Id, X-Clinic-Role, Authorization");

        using var preflightResponse = await fixture.Client.SendAsync(preflightRequest);
        Assert.Equal(HttpStatusCode.NoContent, preflightResponse.StatusCode);
        Assert.Equal("http://localhost:5174", Assert.Single(preflightResponse.Headers.GetValues("Access-Control-Allow-Origin")));
        AssertStandardSecurityHeaders(preflightResponse, expectedFrameOptions: "DENY");
    }

    [Theory]
    [InlineData("Development", null, "SAMEORIGIN")]
    [InlineData("Production", null, "DENY")]
    [InlineData("Production", "SAMEORIGIN", "SAMEORIGIN")]
    public async Task SecurityHeaders_FrameOptions_RespectsEnvironmentAndConfigOverride(
        string environmentName,
        string? configuredFrameOptions,
        string expectedFrameOptions)
    {
        var overrides = new Dictionary<string, string?>();
        if (configuredFrameOptions is not null)
        {
            overrides["SecurityHeaders:FrameOptions"] = configuredFrameOptions;
        }

        await using var fixture = await CreateGatewayFixtureAsync(environmentName, overrides);

        using var response = await fixture.Client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertStandardSecurityHeaders(response, expectedFrameOptions);
    }

    [Theory]
    [InlineData("Testing", null)]
    [InlineData("Production", "false")]
    public async Task RateLimiting_TestingEnvironmentOrDisabledFlag_BypassesLimiter(
        string environmentName,
        string? enabledConfigValue)
    {
        var overrides = new Dictionary<string, string?>
        {
            ["RateLimiting:AuthPermitLimit"] = "1",
            ["RateLimiting:ApiPermitLimit"] = "1",
            ["RateLimiting:WindowSeconds"] = "60"
        };
        if (enabledConfigValue is not null)
        {
            overrides["RateLimiting:Enabled"] = enabledConfigValue;
        }

        await using var fixture = await CreateGatewayFixtureAsync(environmentName, overrides);
        var tenantId = Guid.NewGuid();

        for (var i = 0; i < 5; i++)
        {
            using var loginRequest = CreateClinicAdminLoginRequest(tenantId, "198.51.100.1");
            using var loginResponse = await fixture.Client.SendAsync(loginRequest);
            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            using var catalogRequest = CreatePublicServicesRequest(tenantId, "198.51.100.1");
            using var catalogResponse = await fixture.Client.SendAsync(catalogRequest);
            Assert.Equal(HttpStatusCode.OK, catalogResponse.StatusCode);
        }
    }

    [Fact]
    public async Task RateLimiting_IdentityAndPublicAuthRoutes_ExceedingAuthStrictLimit_Returns429WithRetryAfter()
    {
        await using var fixture = await CreateGatewayFixtureAsync(
            "Testing",
            new Dictionary<string, string?>
            {
                ["RateLimiting:Enabled"] = "true",
                ["RateLimiting:AuthPermitLimit"] = "2",
                ["RateLimiting:ApiPermitLimit"] = "10",
                ["RateLimiting:WindowSeconds"] = "45"
            });

        var tenantId = Guid.NewGuid();

        // /api/identity/* với IP 203.0.113.10
        for (var i = 0; i < 2; i++)
        {
            using var okReq = CreateClinicAdminLoginRequest(tenantId, "203.0.113.10");
            using var okRes = await fixture.Client.SendAsync(okReq);
            Assert.Equal(HttpStatusCode.OK, okRes.StatusCode);
        }

        using var rejectedIdentityReq = CreateClinicAdminLoginRequest(tenantId, "203.0.113.10");
        using var rejectedIdentityRes = await fixture.Client.SendAsync(rejectedIdentityReq);
        Assert.Equal(HttpStatusCode.TooManyRequests, rejectedIdentityRes.StatusCode);
        AssertRetryAfterPresent(rejectedIdentityRes);
        AssertStandardSecurityHeaders(rejectedIdentityRes, expectedFrameOptions: "DENY");
        Assert.True(rejectedIdentityRes.Headers.Contains(CorrelationIdMiddleware.HeaderName));

        // /api/public/tenants/{tenantId}/auth/* với IP khác 203.0.113.20
        for (var i = 0; i < 2; i++)
        {
            using var okAuthReq = CreatePublicPatientLoginRequest(tenantId, "203.0.113.20");
            using var okAuthRes = await fixture.Client.SendAsync(okAuthReq);
            Assert.Equal(HttpStatusCode.OK, okAuthRes.StatusCode);
        }

        using var rejectedPublicAuthReq = CreatePublicPatientLoginRequest(tenantId, "203.0.113.20");
        using var rejectedPublicAuthRes = await fixture.Client.SendAsync(rejectedPublicAuthReq);
        Assert.Equal(HttpStatusCode.TooManyRequests, rejectedPublicAuthRes.StatusCode);
        AssertRetryAfterPresent(rejectedPublicAuthRes);
        AssertStandardSecurityHeaders(rejectedPublicAuthRes, expectedFrameOptions: "DENY");
    }

    [Fact]
    public async Task RateLimiting_StandardApiRoutes_ExceedingApiDefaultLimit_Returns429WhileHealthAndCorsPreflightWork()
    {
        await using var fixture = await CreateGatewayFixtureAsync(
            Environments.Development,
            new Dictionary<string, string?>
            {
                ["RateLimiting:Enabled"] = "true",
                ["RateLimiting:AuthPermitLimit"] = "1",
                ["RateLimiting:ApiPermitLimit"] = "3",
                ["RateLimiting:WindowSeconds"] = "60"
            });

        var tenantId = Guid.NewGuid();
        const string clientIp = "198.51.100.77";

        for (var i = 0; i < 3; i++)
        {
            using var okReq = CreateCatalogServicesRequest(tenantId, clientIp);
            using var okRes = await fixture.Client.SendAsync(okReq);
            Assert.Equal(HttpStatusCode.OK, okRes.StatusCode);
        }

        using var throttledReq = CreateCatalogServicesRequest(tenantId, clientIp);
        using var throttledRes = await fixture.Client.SendAsync(throttledReq);
        Assert.Equal(HttpStatusCode.TooManyRequests, throttledRes.StatusCode);
        AssertRetryAfterPresent(throttledRes);
        AssertStandardSecurityHeaders(throttledRes, expectedFrameOptions: "SAMEORIGIN");

        // /health không bị throttle
        using var healthRes = await fixture.Client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, healthRes.StatusCode);

        // CORS preflight chạy trước UseRateLimiter nên không bị 429
        using var preflightReq = new HttpRequestMessage(
            HttpMethod.Options,
            $"/api/tenants/{tenantId}/catalog/services");
        preflightReq.Headers.Add("Origin", "http://localhost:5174");
        preflightReq.Headers.Add("Access-Control-Request-Method", "GET");
        preflightReq.Headers.Add("X-Forwarded-For", clientIp);

        using var preflightRes = await fixture.Client.SendAsync(preflightReq);
        Assert.Equal(HttpStatusCode.NoContent, preflightRes.StatusCode);
        AssertStandardSecurityHeaders(preflightRes, expectedFrameOptions: "SAMEORIGIN");
    }

    [Fact]
    public async Task RateLimiting_PartitionsByClientIpAndPolicyIndependently()
    {
        await using var fixture = await CreateGatewayFixtureAsync(
            Environments.Production,
            new Dictionary<string, string?>
            {
                ["RateLimiting:Enabled"] = "true",
                ["RateLimiting:AuthPermitLimit"] = "1",
                ["RateLimiting:ApiPermitLimit"] = "2",
                ["RateLimiting:WindowSeconds"] = "60"
            });

        var tenantId = Guid.NewGuid();

        using (var firstAuth = CreateClinicAdminLoginRequest(tenantId, "203.0.113.50"))
        using (var firstAuthRes = await fixture.Client.SendAsync(firstAuth))
        {
            Assert.Equal(HttpStatusCode.OK, firstAuthRes.StatusCode);
        }

        // Cùng IP vượt ngưỡng auth-strict
        using (var secondAuth = CreateClinicAdminLoginRequest(tenantId, "203.0.113.50"))
        using (var secondAuthRes = await fixture.Client.SendAsync(secondAuth))
        {
            Assert.Equal(HttpStatusCode.TooManyRequests, secondAuthRes.StatusCode);
        }

        // Cùng IP nhưng sang policy api-default vẫn được phép
        using (var apiReq = CreatePublicServicesRequest(tenantId, "203.0.113.50"))
        using (var apiRes = await fixture.Client.SendAsync(apiReq))
        {
            Assert.Equal(HttpStatusCode.OK, apiRes.StatusCode);
        }

        // IP khác trên auth-strict vẫn được phép
        using (var otherIpAuth = CreateClinicAdminLoginRequest(tenantId, "203.0.113.51"))
        using (var otherIpAuthRes = await fixture.Client.SendAsync(otherIpAuth))
        {
            Assert.Equal(HttpStatusCode.OK, otherIpAuthRes.StatusCode);
        }
    }

    [Theory]
    [InlineData("/api/identity/clinic-admin/login", GatewayRateLimitingExtensions.AuthStrictPolicyName)]
    [InlineData("/api/identity/token/refresh", GatewayRateLimitingExtensions.AuthStrictPolicyName)]
    [InlineData("/api/public/tenants/11111111-1111-1111-1111-111111111111/auth/login", GatewayRateLimitingExtensions.AuthStrictPolicyName)]
    [InlineData("/api/public/tenants/11111111-1111-1111-1111-111111111111/auth/register", GatewayRateLimitingExtensions.AuthStrictPolicyName)]
    [InlineData("/api/public/tenants/11111111-1111-1111-1111-111111111111/services", GatewayRateLimitingExtensions.ApiDefaultPolicyName)]
    [InlineData("/api/tenants/11111111-1111-1111-1111-111111111111/appointments", GatewayRateLimitingExtensions.ApiDefaultPolicyName)]
    [InlineData("/health", null)]
    public void ResolveRateLimitPolicy_MatchesExpectedRouteGroups(string path, string? expectedPolicy)
    {
        var resolved = GatewayRateLimitingExtensions.ResolveRateLimitPolicy(new PathString(path));
        Assert.Equal(expectedPolicy, resolved);
    }

    private static HttpRequestMessage CreateClinicAdminLoginRequest(Guid tenantId, string clientIp)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/identity/clinic-admin/login")
        {
            Content = JsonContent.Create(new ClinicAdminLoginRequest(
                tenantId,
                "admin@clinic.local",
                "StrongPassword!2026"))
        };
        request.Headers.Add("X-Forwarded-For", clientIp);
        return request;
    }

    private static HttpRequestMessage CreatePublicPatientLoginRequest(Guid tenantId, string clientIp)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/public/tenants/{tenantId}/auth/login")
        {
            Content = JsonContent.Create(new PatientLoginRequest(
                "patient@clinic.local",
                "StrongPassword!2026"))
        };
        request.Headers.Add("X-Forwarded-For", clientIp);
        return request;
    }

    private static HttpRequestMessage CreateCatalogServicesRequest(Guid tenantId, string clientIp)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/catalog/services");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add("X-Forwarded-For", clientIp);
        return request;
    }

    private static HttpRequestMessage CreatePublicServicesRequest(Guid tenantId, string clientIp)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/public/tenants/{tenantId}/services");
        request.Headers.Add("X-Forwarded-For", clientIp);
        return request;
    }

    private static void AssertStandardSecurityHeaders(HttpResponseMessage response, string expectedFrameOptions)
    {
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal(
            "strict-origin-when-cross-origin",
            Assert.Single(response.Headers.GetValues("Referrer-Policy")));
        Assert.Equal(expectedFrameOptions, Assert.Single(response.Headers.GetValues("X-Frame-Options")));
        Assert.Equal(
            "camera=(), microphone=(), geolocation=()",
            Assert.Single(response.Headers.GetValues("Permissions-Policy")));
    }

    private static void AssertRetryAfterPresent(HttpResponseMessage response)
    {
        Assert.True(response.Headers.TryGetValues("Retry-After", out var values));
        var retryAfterRaw = Assert.Single(values);
        Assert.True(int.TryParse(retryAfterRaw, out var retryAfterSeconds));
        Assert.True(retryAfterSeconds >= 1);
    }

    private static async Task<GatewayHardeningFixture> CreateGatewayFixtureAsync(
        string environmentName,
        IReadOnlyDictionary<string, string?>? configOverrides = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environmentName
        });
        builder.WebHost.UseTestServer();
        if (configOverrides is not null)
        {
            builder.Configuration.AddInMemoryCollection(configOverrides);
        }

        builder.Services.AddClinicJwtValidation(builder.Configuration, builder.Environment);
        Program.ConfigureGatewaySecurityHeaders(builder.Services, builder.Configuration, builder.Environment);
        Program.ConfigureGatewayCors(builder.Services, builder.Configuration, builder.Environment);
        Program.ConfigureGatewayRateLimiting(builder.Services, builder.Configuration, builder.Environment);
        builder.Services.AddAuthorization();
        builder.Services.AddHealthChecks();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton<ICatalogServiceClient, StubCatalogServiceClient>();
        builder.Services.AddSingleton<IIdentityServiceClient, StubIdentityServiceClient>();
        builder.Services.AddSingleton(CreateOkProxy<IWebsiteCmsServiceClient>());
        builder.Services.AddSingleton(CreateOkProxy<IBookingServiceClient>());

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<GatewaySecurityHeadersMiddleware>();
        app.UseRouting();
        app.UseCors(Program.GatewayBrowserCorsPolicyName);
        app.UseRateLimiter();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.UseAuthorization();

        app.MapHealthChecks("/health")
            .AllowPlatformScope();
        app.MapCatalogGatewayEndpoints();
        app.MapPublicIdentityGatewayEndpoints();
        app.MapPublicWebsiteGatewayEndpoints();

        await app.StartAsync();
        return new GatewayHardeningFixture(app, app.GetTestClient());
    }

    private sealed class StubCatalogServiceClient : ICatalogServiceClient
    {
        public Task<HttpResponseMessage> ListServicesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { tenantId, items = Array.Empty<object>() })
            });

        public Task<HttpResponseMessage> GetServiceAsync(Guid tenantId, Guid serviceId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> CreateServiceAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> UpdateServiceAsync(Guid tenantId, Guid serviceId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> ListStaffAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> GetStaffAsync(Guid tenantId, Guid staffId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> CreateStaffAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> UpdateStaffAsync(Guid tenantId, Guid staffId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> UpdateStaffScheduleAsync(Guid tenantId, Guid staffId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }

    private sealed class StubIdentityServiceClient : IIdentityServiceClient
    {
        public Task<HttpResponseMessage> CompletePasswordSetupAsync(CompletePasswordSetupRequest request, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> ClinicAdminLoginAsync(ClinicAdminLoginRequest request, string? correlationId, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ClinicAdminLoginResponse(
                    request.TenantId,
                    Guid.NewGuid(),
                    request.Email,
                    RoleNames.ClinicAdmin,
                    "active",
                    "read-model",
                    "jwt",
                    "access-token",
                    "Bearer",
                    DateTimeOffset.UtcNow.AddMinutes(30),
                    "jwt"))
            });

        public Task<HttpResponseMessage> PatientRegisterAsync(Guid tenantId, PatientRegisterRequest request, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> PatientLoginAsync(Guid tenantId, PatientLoginRequest request, string? correlationId, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    accessToken = "access-token",
                    tokenType = "Bearer",
                    expiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(30),
                    tenantId,
                    accountId = Guid.NewGuid(),
                    patientId = Guid.NewGuid(),
                    fullName = "Patient Demo",
                    email = request.Email,
                    role = RoleNames.Patient,
                    refreshToken = "refresh-token"
                })
            });

        public Task<HttpResponseMessage> PatientForgotPasswordAsync(Guid tenantId, PatientForgotPasswordRequest request, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> PatientVerifyOtpAsync(Guid tenantId, PatientVerifyOtpRequest request, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> RefreshTokenAsync(RefreshTokenRequest request, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }

    private static T CreateOkProxy<T>() where T : class
        => DispatchProxy.Create<T, OkHttpProxy>();

    private class OkHttpProxy : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { ok = true })
            });
    }

    private sealed record GatewayHardeningFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
