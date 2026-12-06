using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using TenantService.Domain.Tenants;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using TenantService.Api.Endpoints;
using TenantService.Api.Middleware;
using TenantService.Application;
using TenantService.Application.Operations;
using TenantService.Application.Plans;
using TenantService.Application.SystemSettings;
using TenantService.Application.Tenants;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Kiểm thử Production / AllowPlaceholderHeaderFallback=false lockdown tại TenantService endpoints.
/// </summary>
public sealed class TenantLockdownTests
{
    private const string SigningKey = "clinic-saas-tenant-lockdown-test-key-32-bytes!";
    private const string Issuer = "clinic-saas-identity";
    private const string Audience = "clinic-saas-api";

    [Theory]
    [InlineData("Production", true)]
    [InlineData("Development", false)]
    public async Task Endpoints_InLockdown_RejectRawRoleHeadersWith401(
        string environmentName,
        bool allowFallback)
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateFixtureAsync(environmentName, allowFallback, tenantId);

        using var settingsReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/system-settings");
        settingsReq.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        settingsReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fixture.Client.SendAsync(settingsReq)).StatusCode);

        using var tenantsReq = new HttpRequestMessage(HttpMethod.Get, "/api/tenants");
        tenantsReq.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fixture.Client.SendAsync(tenantsReq)).StatusCode);

        using var platformReq = new HttpRequestMessage(HttpMethod.Get, "/api/owner/platform-settings");
        platformReq.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fixture.Client.SendAsync(platformReq)).StatusCode);

        using var plansReq = new HttpRequestMessage(HttpMethod.Get, "/api/owner/plans");
        plansReq.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fixture.Client.SendAsync(plansReq)).StatusCode);
    }

    [Fact]
    public async Task Endpoints_InLockdown_EnforceJwtRolesAcrossClinicAndOwnerRoutes()
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateFixtureAsync(Environments.Production, allowFallback: false, tenantId);

        var clinicJwt = CreateSignedJwt(tenantId, RoleNames.ClinicAdmin);
        var ownerJwt = CreateSignedJwt(tenantId, RoleNames.OwnerSuperAdmin);

        using var clinicSettingsReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/system-settings");
        clinicSettingsReq.Headers.Add("Authorization", $"Bearer {clinicJwt}");
        Assert.Equal(HttpStatusCode.OK, (await fixture.Client.SendAsync(clinicSettingsReq)).StatusCode);

        using var ownerOnSettingsReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/system-settings");
        ownerOnSettingsReq.Headers.Add("Authorization", $"Bearer {ownerJwt}");
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Client.SendAsync(ownerOnSettingsReq)).StatusCode);

        using var ownerTenantsReq = new HttpRequestMessage(HttpMethod.Get, "/api/tenants");
        ownerTenantsReq.Headers.Add("Authorization", $"Bearer {ownerJwt}");
        Assert.Equal(HttpStatusCode.OK, (await fixture.Client.SendAsync(ownerTenantsReq)).StatusCode);

        using var clinicOnTenantsReq = new HttpRequestMessage(HttpMethod.Get, "/api/tenants");
        clinicOnTenantsReq.Headers.Add("Authorization", $"Bearer {clinicJwt}");
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Client.SendAsync(clinicOnTenantsReq)).StatusCode);

        using var ownerPlatformReq = new HttpRequestMessage(HttpMethod.Get, "/api/owner/platform-settings");
        ownerPlatformReq.Headers.Add("Authorization", $"Bearer {ownerJwt}");
        Assert.Equal(HttpStatusCode.OK, (await fixture.Client.SendAsync(ownerPlatformReq)).StatusCode);

        using var clinicOnPlatformReq = new HttpRequestMessage(HttpMethod.Get, "/api/owner/platform-settings");
        clinicOnPlatformReq.Headers.Add("Authorization", $"Bearer {clinicJwt}");
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Client.SendAsync(clinicOnPlatformReq)).StatusCode);
    }

    private static async Task<Fixture> CreateFixtureAsync(string environmentName, bool allowFallback, Guid seededTenantId)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environmentName });
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = false;
            options.ValidateOnBuild = false;
        });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtValidation:Enabled"] = "true",
            ["JwtValidation:AllowPlaceholderHeaderFallback"] = allowFallback ? "true" : "false",
            ["IdentityService:ClinicAdminJwt:SigningKey"] = SigningKey,
            ["IdentityService:ClinicAdminJwt:Issuer"] = Issuer,
            ["IdentityService:ClinicAdminJwt:Audience"] = Audience
        });
        builder.Services.AddClinicJwtValidation(builder.Configuration, builder.Environment);
        builder.Services.AddTenantServiceApplication();
        builder.Services.AddSingleton<ITenantRepository>(new StubTenantRepository());
        builder.Services.AddSingleton<ITenantSystemSettingsRepository>(new StubSettingsRepository(seededTenantId));
        builder.Services.AddSingleton<IOwnerPlatformSettingsRepository>(new StubPlatformSettingsRepository());
        builder.Services.AddSingleton<IOwnerAuditLogRepository>(new StubAuditLogRepository());
        builder.Services.AddSingleton<IOwnerPlanCatalogRepository>(new StubPlanCatalogRepository());

        var app = builder.Build();
        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<TenantService.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapTenantEndpoints();
        app.MapTenantSystemSettingsEndpoints();
        app.MapOwnerOperationsEndpoints();
        app.MapOwnerPlanCatalogEndpoints();
        await app.StartAsync();

        return new Fixture(app, app.GetTestClient());
    }

    private static string CreateSignedJwt(Guid tenantId, string role)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims:
            [
                new("sub", Guid.NewGuid().ToString("D")),
                new("tenant_id", tenantId.ToString("D")),
                new("role", role)
            ],
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler { MapInboundClaims = false }.WriteToken(token);
    }

    private sealed class StubTenantRepository : ITenantRepository
    {
        public Task<Result<Tenant>> CreateAsync(Tenant tenant, CancellationToken cancellationToken)
            => throw new NotImplementedException();
        public Task<Tenant?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult<Tenant?>(null);
        public Task<TenantListPage> ListAsync(TenantListQuery query, CancellationToken cancellationToken)
            => Task.FromResult(new TenantListPage([], 0, query.Limit, query.Offset));
        public Task<Result<Tenant>> UpdateStatusAsync(Guid tenantId, TenantStatus status, DateTimeOffset now, CancellationToken cancellationToken)
            => throw new NotImplementedException();
    }

    private sealed class StubSettingsRepository(Guid seededTenantId) : ITenantSystemSettingsRepository
    {
        public Task<TenantSystemSettingsResponse?> GetAsync(Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult<TenantSystemSettingsResponse?>(tenantId == seededTenantId
                ? new TenantSystemSettingsResponse(
                    tenantId,
                    new ClinicInfoSettingsDto("Aurora", "", "", "HCM", "1900-1000", "contact@aurora.vn"),
                    [], [], [], [],
                    new AnalyticsTrackerSettingsDto("", "", false, true),
                    [],
                    null, null, DateTimeOffset.UtcNow, "stub")
                : null);

        public Task<TenantSystemSettingsResponse?> UpsertAsync(
            Guid tenantId,
            UpsertTenantSystemSettingsRequest request,
            string actor,
            string? correlationId,
            DateTimeOffset now,
            CancellationToken cancellationToken)
            => Task.FromResult<TenantSystemSettingsResponse?>(null);
    }

    private sealed class StubPlatformSettingsRepository : IOwnerPlatformSettingsRepository
    {
        public Task<OwnerPlatformSettingsResponse> GetAsync(CancellationToken cancellationToken)
            => Task.FromResult(new OwnerPlatformSettingsResponse(
                "clinicos.vn", "edge.clinicos.vn", "_clinicos", true, 90, 6, true, true,
                [], [], DateTimeOffset.UtcNow, null, null, "stub"));

        public Task<OwnerPlatformSettingsResponse> UpdateAsync(
            UpdateOwnerPlatformSettingsRequest request,
            string actor,
            DateTimeOffset now,
            CancellationToken cancellationToken)
            => GetAsync(cancellationToken);
    }

    private sealed class StubAuditLogRepository : IOwnerAuditLogRepository
    {
        public Task<OwnerAuditLogListResponse> ListAsync(OwnerAuditLogQuery query, CancellationToken cancellationToken)
            => Task.FromResult(new OwnerAuditLogListResponse([], 0, query.Limit, query.Offset, 0, 0, "stub"));

        public Task RecordAsync(OwnerAuditLogWriteModel entry, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed class StubPlanCatalogRepository : IOwnerPlanCatalogRepository
    {
        public Task<OwnerPlanCatalogResponse> ListPlansAsync(CancellationToken cancellationToken)
            => Task.FromResult(new OwnerPlanCatalogResponse([]));
        public Task<OwnerModuleCatalogResponse> ListModulesAsync(CancellationToken cancellationToken)
            => Task.FromResult(new OwnerModuleCatalogResponse([]));
        public Task<TenantPlanAssignmentListResponse> ListTenantPlanAssignmentsAsync(CancellationToken cancellationToken)
            => Task.FromResult(new TenantPlanAssignmentListResponse([]));
        public Task<Result<BulkChangeTenantPlanResponse>> BulkChangeTenantPlansAsync(
            BulkChangeTenantPlanRequest request,
            string? actorUserId,
            DateTimeOffset now,
            CancellationToken cancellationToken)
            => throw new NotImplementedException();
    }

    private sealed record Fixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
