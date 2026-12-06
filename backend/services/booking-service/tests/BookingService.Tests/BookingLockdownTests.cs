using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using BookingService.Api.Endpoints;
using BookingService.Application;
using BookingService.Application.Appointments;
using BookingService.Domain.Entities;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using NSubstitute;
using Xunit;

namespace BookingService.Tests;

/// <summary>
/// Kiểm thử Production / AllowPlaceholderHeaderFallback=false lockdown tại BookingEndpoints.
/// </summary>
public sealed class BookingLockdownTests
{
    private const string SigningKey = "clinic-saas-booking-lockdown-test-key-32-bytes!";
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
        var patientId = Guid.NewGuid();

        using var apptsReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments");
        apptsReq.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        apptsReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fixture.Client.SendAsync(apptsReq)).StatusCode);

        using var portalReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/appointments");
        portalReq.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        portalReq.Headers.Add("X-Clinic-Role", RoleNames.Patient);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fixture.Client.SendAsync(portalReq)).StatusCode);
    }

    [Fact]
    public async Task Endpoints_InLockdown_EnforceJwtRolesAndPatientScope()
    {
        await using var fixture = await CreateFixtureAsync(Environments.Production, allowFallback: false);
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var otherPatientId = Guid.NewGuid();

        fixture.Repository.ListPatientAppointmentHistoryAsync(tenantId, patientId, Arg.Any<int>())
            .Returns([]);

        var clinicJwt = CreateSignedJwt(tenantId, RoleNames.ClinicAdmin);
        var ownerJwt = CreateSignedJwt(tenantId, RoleNames.OwnerSuperAdmin);
        var patientJwt = CreateSignedJwt(tenantId, RoleNames.Patient, patientId);

        using var clinicReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments");
        clinicReq.Headers.Add("Authorization", $"Bearer {clinicJwt}");
        Assert.Equal(HttpStatusCode.OK, (await fixture.Client.SendAsync(clinicReq)).StatusCode);

        using var ownerReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments");
        ownerReq.Headers.Add("Authorization", $"Bearer {ownerJwt}");
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Client.SendAsync(ownerReq)).StatusCode);

        using var patientOnAdminReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments");
        patientOnAdminReq.Headers.Add("Authorization", $"Bearer {patientJwt}");
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Client.SendAsync(patientOnAdminReq)).StatusCode);

        using var ownPortalReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/appointments");
        ownPortalReq.Headers.Add("Authorization", $"Bearer {patientJwt}");
        Assert.Equal(HttpStatusCode.OK, (await fixture.Client.SendAsync(ownPortalReq)).StatusCode);

        using var crossPortalReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{otherPatientId}/appointments");
        crossPortalReq.Headers.Add("Authorization", $"Bearer {patientJwt}");
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Client.SendAsync(crossPortalReq)).StatusCode);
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
        var repo = Substitute.For<IAppointmentRepository>();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(repo);
        builder.Services.AddScoped<BookingHandler>();

        var app = builder.Build();
        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapBookingEndpoints();
        await app.StartAsync();

        return new Fixture(app, app.GetTestClient(), repo);
    }

    private static string CreateSignedJwt(Guid tenantId, string role, Guid? patientId = null)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new List<Claim>
        {
            new("sub", Guid.NewGuid().ToString("D")),
            new("tenant_id", tenantId.ToString("D")),
            new("role", role)
        };
        if (patientId.HasValue)
        {
            claims.Add(new Claim("patient_id", patientId.Value.ToString("D")));
        }

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler { MapInboundClaims = false }.WriteToken(token);
    }

    private sealed record Fixture(
        WebApplication App,
        HttpClient Client,
        IAppointmentRepository Repository) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
