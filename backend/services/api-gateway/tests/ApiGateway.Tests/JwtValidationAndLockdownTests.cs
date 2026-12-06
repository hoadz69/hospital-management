using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Catalog;
using ApiGateway.Application.Customer;
using ApiGateway.Application.Monitoring;
using ApiGateway.Application.Templates;
using ApiGateway.Application.Tenants;
using ApiGateway.Infrastructure.Catalog;
using ApiGateway.Infrastructure.Http;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Monitoring;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Kiểm thử xác thực chữ ký JWT HMAC-SHA256 dùng chung trong BuildingBlocks và khóa header placeholder trong Production/Lockdown tại API Gateway.
/// </summary>
public sealed class JwtValidationAndLockdownTests
{
    private const string SigningKey = "clinic-saas-gateway-jwt-test-key-minimum-32-bytes";
    private const string Issuer = "clinic-saas-identity";
    private const string Audience = "clinic-saas-api";

    [Fact]
    public async Task SignedHs256Jwt_ValidClinicAdminAndOwner_PassesAndPopulatesValidatedUserContext()
    {
        await using var fixture = await CreateLockdownFixtureAsync(
            environmentName: Environments.Production,
            jwtEnabled: true,
            allowPlaceholderFallback: true);

        var tenantId = Guid.NewGuid();
        var clinicJwt = CreateSignedJwt(
            SigningKey,
            Issuer,
            Audience,
            DateTime.UtcNow.AddMinutes(20),
            new Dictionary<string, object?>
            {
                ["sub"] = Guid.NewGuid().ToString("D"),
                ["email"] = "admin@clinic.vn",
                ["tenant_id"] = tenantId.ToString("D"),
                ["role"] = RoleNames.ClinicAdmin
            });

        using var clinicReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/catalog/services");
        clinicReq.Headers.Add("Authorization", $"Bearer {clinicJwt}");
        using var clinicRes = await fixture.Client.SendAsync(clinicReq);
        Assert.Equal(HttpStatusCode.OK, clinicRes.StatusCode);

        var ownerJwt = CreateSignedJwt(
            SigningKey,
            Issuer,
            Audience,
            DateTime.UtcNow.AddMinutes(20),
            new Dictionary<string, object?>
            {
                ["sub"] = Guid.NewGuid().ToString("D"),
                ["email"] = "owner@clinicsaas.vn",
                ["role"] = RoleNames.OwnerSuperAdmin
            });

        using var ownerReq = new HttpRequestMessage(HttpMethod.Get, "/api/owner/monitoring/health");
        ownerReq.Headers.Add("Authorization", $"Bearer {ownerJwt}");
        using var ownerRes = await fixture.Client.SendAsync(ownerReq);
        Assert.Equal(HttpStatusCode.OK, ownerRes.StatusCode);
    }

    [Theory]
    [InlineData("alg_none")]
    [InlineData("tampered_sig")]
    [InlineData("expired")]
    [InlineData("wrong_issuer")]
    [InlineData("wrong_audience")]
    [InlineData("malformed")]
    public async Task InvalidOrUnsignedJwt_WhenJwtValidationEnabled_Returns401EvenWithHeaders(string mode)
    {
        await using var fixture = await CreateLockdownFixtureAsync(
            environmentName: Environments.Development,
            jwtEnabled: true,
            allowPlaceholderFallback: true);

        var tenantId = Guid.NewGuid();
        var badToken = mode switch
        {
            "alg_none" => CreateUnsignedJwt(new Dictionary<string, object?>
            {
                ["tenant_id"] = tenantId.ToString("D"),
                ["role"] = RoleNames.ClinicAdmin,
                ["exp"] = DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds()
            }),
            "tampered_sig" => TamperSignature(CreateSignedJwt(
                SigningKey,
                Issuer,
                Audience,
                DateTime.UtcNow.AddMinutes(10),
                new Dictionary<string, object?>
                {
                    ["tenant_id"] = tenantId.ToString("D"),
                    ["role"] = RoleNames.ClinicAdmin
                })),
            "expired" => CreateSignedJwt(
                SigningKey,
                Issuer,
                Audience,
                DateTime.UtcNow.AddMinutes(-5),
                new Dictionary<string, object?>
                {
                    ["tenant_id"] = tenantId.ToString("D"),
                    ["role"] = RoleNames.ClinicAdmin
                },
                notBefore: DateTime.UtcNow.AddMinutes(-30)),
            "wrong_issuer" => CreateSignedJwt(
                SigningKey,
                "evil-issuer",
                Audience,
                DateTime.UtcNow.AddMinutes(10),
                new Dictionary<string, object?>
                {
                    ["tenant_id"] = tenantId.ToString("D"),
                    ["role"] = RoleNames.ClinicAdmin
                }),
            "wrong_audience" => CreateSignedJwt(
                SigningKey,
                Issuer,
                "wrong-audience",
                DateTime.UtcNow.AddMinutes(10),
                new Dictionary<string, object?>
                {
                    ["tenant_id"] = tenantId.ToString("D"),
                    ["role"] = RoleNames.ClinicAdmin
                }),
            _ => "not.a.valid-jwt"
        };

        using var req = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/catalog/services");
        req.Headers.Add("Authorization", $"Bearer {badToken}");
        req.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        req.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var res = await fixture.Client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Theory]
    [InlineData("Production", true)]
    [InlineData("Development", false)]
    public async Task HeaderLockdown_ProductionOrDisabledFallback_IgnoresUnauthenticatedRoleHeaders(
        string environmentName,
        bool allowFallbackConfigValue)
    {
        await using var fixture = await CreateLockdownFixtureAsync(
            environmentName: environmentName,
            jwtEnabled: true,
            allowPlaceholderFallback: allowFallbackConfigValue);

        var tenantId = Guid.NewGuid();

        using var clinicHeaderOnlyReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/catalog/services");
        clinicHeaderOnlyReq.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        clinicHeaderOnlyReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        using var clinicHeaderOnlyRes = await fixture.Client.SendAsync(clinicHeaderOnlyReq);
        Assert.Equal(HttpStatusCode.Forbidden, clinicHeaderOnlyRes.StatusCode);

        using var ownerHeaderOnlyReq = new HttpRequestMessage(HttpMethod.Get, "/api/owner/monitoring/health");
        ownerHeaderOnlyReq.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        using var ownerHeaderOnlyRes = await fixture.Client.SendAsync(ownerHeaderOnlyReq);
        Assert.Equal(HttpStatusCode.Forbidden, ownerHeaderOnlyRes.StatusCode);

        using var tenantsHeaderOnlyReq = new HttpRequestMessage(HttpMethod.Get, "/api/tenants");
        tenantsHeaderOnlyReq.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        using var tenantsHeaderOnlyRes = await fixture.Client.SendAsync(tenantsHeaderOnlyReq);
        Assert.Equal(HttpStatusCode.Forbidden, tenantsHeaderOnlyRes.StatusCode);
    }

    [Fact]
    public async Task HeaderLockdown_ClinicAdminJwtWithSpoofedOwnerHeader_ReturnsForbiddenOnOwnerRoutes()
    {
        await using var fixture = await CreateLockdownFixtureAsync(
            environmentName: Environments.Production,
            jwtEnabled: true,
            allowPlaceholderFallback: false);

        var clinicJwt = CreateSignedJwt(
            SigningKey,
            Issuer,
            Audience,
            DateTime.UtcNow.AddMinutes(15),
            new Dictionary<string, object?>
            {
                ["sub"] = Guid.NewGuid().ToString("D"),
                ["tenant_id"] = Guid.NewGuid().ToString("D"),
                ["role"] = RoleNames.ClinicAdmin
            });

        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/owner/monitoring/health");
        req.Headers.Add("Authorization", $"Bearer {clinicJwt}");
        req.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var res = await fixture.Client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task GatewayForwardingHeadersHandler_InLockdown_ForwardsAuthorizationAndStripsPlaceholderRoleHeaders()
    {
        var recordedRequests = new List<HttpRequestMessage>();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtValidation:Enabled"] = "true",
            ["IdentityService:ClinicAdminJwt:SigningKey"] = SigningKey,
            ["IdentityService:ClinicAdminJwt:Issuer"] = Issuer,
            ["IdentityService:ClinicAdminJwt:Audience"] = Audience
        });
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddTransient<GatewayForwardingHeadersHandler>();
        builder.Services.AddSingleton(new RecordingHandler(recordedRequests));
        builder.Services.AddClinicJwtValidation(builder.Configuration, builder.Environment);
        builder.Services.AddHttpClient<ICatalogServiceClient, CatalogServiceClient>(c =>
            c.BaseAddress = new Uri("http://catalog.local"))
            .AddHttpMessageHandler<GatewayForwardingHeadersHandler>()
            .ConfigurePrimaryHttpMessageHandler(sp => sp.GetRequiredService<RecordingHandler>());
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapCatalogGatewayEndpoints();
        await app.StartAsync();

        try
        {
            using var client = app.GetTestClient();
            var tenantId = Guid.NewGuid();
            var clinicJwt = CreateSignedJwt(
                SigningKey,
                Issuer,
                Audience,
                DateTime.UtcNow.AddMinutes(15),
                new Dictionary<string, object?>
                {
                    ["sub"] = Guid.NewGuid().ToString("D"),
                    ["tenant_id"] = tenantId.ToString("D"),
                    ["role"] = RoleNames.ClinicAdmin
                });

            using var req = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/catalog/services");
            req.Headers.Add("Authorization", $"Bearer {clinicJwt}");
            req.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
            req.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

            using var res = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);

            var forwarded = Assert.Single(recordedRequests);
            Assert.True(forwarded.Headers.Contains("Authorization"));
            Assert.False(forwarded.Headers.Contains("X-Clinic-Role"));
            Assert.False(forwarded.Headers.Contains("X-Owner-Role"));
        }
        finally
        {
            await app.DisposeAsync();
        }
    }

    private static async Task<LockdownFixture> CreateLockdownFixtureAsync(
        string environmentName,
        bool jwtEnabled,
        bool allowPlaceholderFallback)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environmentName
        });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtValidation:Enabled"] = jwtEnabled ? "true" : "false",
            ["JwtValidation:AllowPlaceholderHeaderFallback"] = allowPlaceholderFallback ? "true" : "false",
            ["IdentityService:ClinicAdminJwt:SigningKey"] = SigningKey,
            ["IdentityService:ClinicAdminJwt:Issuer"] = Issuer,
            ["IdentityService:ClinicAdminJwt:Audience"] = Audience
        });
        builder.Services.AddClinicJwtValidation(builder.Configuration, builder.Environment);
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(CreateOkProxy<ICatalogServiceClient>());
        builder.Services.AddSingleton(CreateOkProxy<ITenantServiceClient>());
        builder.Services.AddSingleton(CreateOkProxy<ITemplateServiceClient>());
        builder.Services.AddSingleton<IPlatformMonitoringService>(new StubPlatformMonitoringService());

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapCatalogGatewayEndpoints();
        app.MapTenantEndpoints();
        app.MapOwnerOperationsGatewayEndpoints();
        await app.StartAsync();

        return new LockdownFixture(app, app.GetTestClient());
    }

    private static string CreateSignedJwt(
        string signingKey,
        string issuer,
        string audience,
        DateTime expiresUtc,
        IReadOnlyDictionary<string, object?> claims,
        DateTime? notBefore = null)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var jwtClaims = new List<Claim>();
        foreach (var pair in claims)
        {
            if (pair.Value is not null)
            {
                jwtClaims.Add(new Claim(pair.Key, pair.Value.ToString()!));
            }
        }

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: jwtClaims,
            notBefore: notBefore ?? DateTime.UtcNow.AddMinutes(-1),
            expires: expiresUtc,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler { MapInboundClaims = false }.WriteToken(token);
    }

    private static string CreateUnsignedJwt(IReadOnlyDictionary<string, object?> payloadClaims)
    {
        var headerJson = JsonSerializer.Serialize(new { alg = "none", typ = "JWT" });
        var payloadJson = JsonSerializer.Serialize(payloadClaims);
        return $"{EncodeBase64Url(headerJson)}.{EncodeBase64Url(payloadJson)}.sig";
    }

    private static string TamperSignature(string jwt)
    {
        var parts = jwt.Split('.');
        var sig = parts[2];
        var tamperedChar = sig[^1] == 'A' ? 'B' : 'A';
        return $"{parts[0]}.{parts[1]}.{sig[..^1]}{tamperedChar}";
    }

    private static string EncodeBase64Url(string value)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private sealed class RecordingHandler(List<HttpRequestMessage> recorded) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            recorded.Add(request);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { items = Array.Empty<object>(), total = 0 })
            });
        }
    }

    private static T CreateOkProxy<T>() where T : class
    {
        return System.Reflection.DispatchProxy.Create<T, OkHttpProxy>();
    }

    private class OkHttpProxy : System.Reflection.DispatchProxy
    {
        protected override object? Invoke(System.Reflection.MethodInfo? targetMethod, object?[]? args)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { items = Array.Empty<object>(), total = 0 })
            });
        }
    }

    private sealed class StubPlatformMonitoringService : IPlatformMonitoringService
    {
        public Task<OwnerMonitoringHealthResponse> GetHealthAsync(string? group, string? status, string? search, CancellationToken cancellationToken)
            => Task.FromResult(new OwnerMonitoringHealthResponse(
                "healthy", 1, 0, 0, 1, 5, 0.0, DateTimeOffset.UtcNow, [], [], "test"));
    }

    private sealed record LockdownFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
