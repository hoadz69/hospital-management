using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using RealtimeGateway.Api.Endpoints;
using RealtimeGateway.Application;
using RealtimeGateway.Infrastructure;
using Xunit;

namespace RealtimeGateway.Tests;

/// <summary>
/// Kiểm thử xác thực JWT HMAC-SHA256 và khóa header placeholder trên SignalR hub `/hubs/clinic-events`.
/// </summary>
public sealed class RealtimeJwtValidationAndLockdownTests
{
    private const string SigningKey = "clinic-saas-realtime-jwt-test-key-minimum-32-bytes";
    private const string Issuer = "clinic-saas-identity";
    private const string Audience = "clinic-saas-api";

    [Theory]
    [InlineData(RoleNames.ClinicAdmin)]
    [InlineData(RoleNames.OwnerSuperAdmin)]
    public async Task Negotiate_ValidSignedAccessToken_InProductionLockdown_ReturnsOk(string role)
    {
        await using var fixture = await CreateFixtureAsync(Environments.Production, jwtEnabled: true, allowFallback: false);
        var tenantId = Guid.NewGuid();
        var jwt = CreateSignedJwt(
            SigningKey,
            Issuer,
            Audience,
            DateTime.UtcNow.AddMinutes(15),
            new Dictionary<string, object?>
            {
                ["sub"] = Guid.NewGuid().ToString("D"),
                ["tenant_id"] = tenantId.ToString("D"),
                ["role"] = role
            });

        using var response = await fixture.Client.PostAsync(
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(jwt)}",
            content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("alg_none")]
    [InlineData("tampered")]
    [InlineData("expired")]
    [InlineData("wrong_issuer")]
    public async Task Negotiate_InvalidOrUnsignedJwt_Returns401EvenWithRoleHeaders(string kind)
    {
        await using var fixture = await CreateFixtureAsync(Environments.Development, jwtEnabled: true, allowFallback: true);
        var tenantId = Guid.NewGuid();

        var badToken = kind switch
        {
            "alg_none" => CreateUnsignedJwt(new Dictionary<string, object?>
            {
                ["tenant_id"] = tenantId.ToString("D"),
                ["role"] = RoleNames.ClinicAdmin
            }),
            "tampered" => TamperSignature(CreateSignedJwt(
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
                notBefore: DateTime.UtcNow.AddMinutes(-20)),
            _ => CreateSignedJwt(
                SigningKey,
                "wrong-issuer",
                Audience,
                DateTime.UtcNow.AddMinutes(10),
                new Dictionary<string, object?>
                {
                    ["tenant_id"] = tenantId.ToString("D"),
                    ["role"] = RoleNames.ClinicAdmin
                })
        };

        using var req = new HttpRequestMessage(
            HttpMethod.Post,
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(badToken)}");
        req.Headers.Add(TenantContextMiddleware.TenantHeaderName, tenantId.ToString("D"));
        req.Headers.Add(AuthRbacPlaceholderMiddleware.ClinicRoleHeaderName, RoleNames.ClinicAdmin);

        using var res = await fixture.Client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Theory]
    [InlineData("Production", true)]
    [InlineData("Development", false)]
    public async Task Negotiate_ProductionOrDisabledFallback_IgnoresUnauthenticatedRoleHeaders(
        string environmentName,
        bool allowFallback)
    {
        await using var fixture = await CreateFixtureAsync(environmentName, jwtEnabled: true, allowFallback: allowFallback);
        var tenantId = Guid.NewGuid();

        using var clinicReq = new HttpRequestMessage(HttpMethod.Post, "/hubs/clinic-events/negotiate?negotiateVersion=1");
        clinicReq.Headers.Add(TenantContextMiddleware.TenantHeaderName, tenantId.ToString("D"));
        clinicReq.Headers.Add(AuthRbacPlaceholderMiddleware.ClinicRoleHeaderName, RoleNames.ClinicAdmin);
        using var clinicRes = await fixture.Client.SendAsync(clinicReq);
        Assert.Equal(HttpStatusCode.Forbidden, clinicRes.StatusCode);

        using var ownerReq = new HttpRequestMessage(HttpMethod.Post, "/hubs/clinic-events/negotiate?negotiateVersion=1");
        ownerReq.Headers.Add(TenantContextMiddleware.TenantHeaderName, tenantId.ToString("D"));
        ownerReq.Headers.Add(AuthRbacPlaceholderMiddleware.OwnerRoleHeaderName, RoleNames.OwnerSuperAdmin);
        using var ownerRes = await fixture.Client.SendAsync(ownerReq);
        Assert.Equal(HttpStatusCode.Forbidden, ownerRes.StatusCode);
    }

    [Fact]
    public async Task Negotiate_SignedPatientJwt_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync(Environments.Production, jwtEnabled: true, allowFallback: false);
        var tenantId = Guid.NewGuid();
        var patientJwt = CreateSignedJwt(
            SigningKey,
            Issuer,
            Audience,
            DateTime.UtcNow.AddMinutes(15),
            new Dictionary<string, object?>
            {
                ["sub"] = Guid.NewGuid().ToString("D"),
                ["tenant_id"] = tenantId.ToString("D"),
                ["patient_id"] = Guid.NewGuid().ToString("D"),
                ["role"] = RoleNames.Patient
            });

        using var response = await fixture.Client.PostAsync(
            $"/hubs/clinic-events/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(patientJwt)}",
            content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static async Task<RealtimeFixture> CreateFixtureAsync(
        string environmentName,
        bool jwtEnabled,
        bool allowFallback)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environmentName
        });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtValidation:Enabled"] = jwtEnabled ? "true" : "false",
            ["JwtValidation:AllowPlaceholderHeaderFallback"] = allowFallback ? "true" : "false",
            ["IdentityService:ClinicAdminJwt:SigningKey"] = SigningKey,
            ["IdentityService:ClinicAdminJwt:Issuer"] = Issuer,
            ["IdentityService:ClinicAdminJwt:Audience"] = Audience
        });
        builder.Services.AddClinicJwtValidation(builder.Configuration, builder.Environment);
        builder.Services.AddRealtimeGatewayApplication();
        builder.Services.AddRealtimeGatewayInfrastructure();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSignalR();

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapClinicRealtimeHubs();
        await app.StartAsync();

        return new RealtimeFixture(app, app.GetTestClient());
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
        var jwtClaims = claims
            .Where(pair => pair.Value is not null)
            .Select(pair => new Claim(pair.Key, pair.Value!.ToString()!))
            .ToArray();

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

    private sealed record RealtimeFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
