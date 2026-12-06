using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Reports;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using ReportService.Api.Endpoints;
using ReportService.Application;
using ReportService.Application.Reports;
using Xunit;

namespace ReportService.Tests;

/// <summary>
/// Kiểm thử Production / AllowPlaceholderHeaderFallback=false lockdown tại ReportService endpoints.
/// </summary>
public sealed class ReportLockdownTests
{
    private const string SigningKey = "clinic-saas-report-lockdown-test-key-32-bytes!";
    private const string Issuer = "clinic-saas-identity";
    private const string Audience = "clinic-saas-api";

    [Theory]
    [InlineData("Production", true)]
    [InlineData("Development", false)]
    public async Task Endpoints_InLockdown_RejectRawClinicRoleHeaderWith401(
        string environmentName,
        bool allowFallback)
    {
        await using var fixture = await CreateFixtureAsync(environmentName, allowFallback);
        var tenantId = Guid.NewGuid();

        using var dashboardReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/dashboard/overview");
        dashboardReq.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        dashboardReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fixture.Client.SendAsync(dashboardReq)).StatusCode);

        using var exportsReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/reports/export-requests");
        exportsReq.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        exportsReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fixture.Client.SendAsync(exportsReq)).StatusCode);
    }

    [Fact]
    public async Task Endpoints_InLockdown_AllowValidClinicAdminJwtAndRejectWrongRoleWith403()
    {
        await using var fixture = await CreateFixtureAsync(Environments.Production, allowFallback: false);
        var tenantId = Guid.NewGuid();

        var clinicJwt = CreateSignedJwt(tenantId, RoleNames.ClinicAdmin);
        var ownerJwt = CreateSignedJwt(tenantId, RoleNames.OwnerSuperAdmin);

        using var clinicReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/dashboard/overview");
        clinicReq.Headers.Add("Authorization", $"Bearer {clinicJwt}");
        Assert.Equal(HttpStatusCode.OK, (await fixture.Client.SendAsync(clinicReq)).StatusCode);

        using var ownerReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/dashboard/overview");
        ownerReq.Headers.Add("Authorization", $"Bearer {ownerJwt}");
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Client.SendAsync(ownerReq)).StatusCode);
    }

    private static async Task<Fixture> CreateFixtureAsync(string environmentName, bool allowFallback)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environmentName });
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
        builder.Services.AddReportServiceApplication();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton<IClinicDashboardRepository, StubDashboardRepository>();
        builder.Services.AddSingleton<IReportExportRepository, StubExportRepository>();

        var app = builder.Build();
        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapReportExportEndpoints();
        app.MapClinicDashboardEndpoints();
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

    private sealed class StubDashboardRepository : IClinicDashboardRepository
    {
        public Task<DashboardOverviewResponse> GetOverviewAsync(Guid tenantId, DateOnly dateUtc, CancellationToken cancellationToken)
            => Task.FromResult(new DashboardOverviewResponse(
                tenantId,
                dateUtc,
                new DashboardKpiSummaryDto(0, 0, 0, 0, 0, 0, 0),
                [],
                [],
                "stub",
                DateTimeOffset.UtcNow));
    }

    private sealed class StubExportRepository : IReportExportRepository
    {
        public Task<ReportExportResponse> RegisterExportRequestAsync(ReportExportResponse request, string? correlationId, CancellationToken cancellationToken)
            => Task.FromResult(request);
        public Task<ReportExportQueryResult> ListExportRequestsAsync(Guid tenantId, int limit, CancellationToken cancellationToken)
            => Task.FromResult(new ReportExportQueryResult([], 0));
        public Task<ReportExportResponse?> GetExportRequestAsync(Guid tenantId, Guid exportRequestId, CancellationToken cancellationToken)
            => Task.FromResult<ReportExportResponse?>(null);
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
