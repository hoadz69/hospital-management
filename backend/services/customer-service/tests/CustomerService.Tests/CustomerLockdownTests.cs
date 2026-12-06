using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Identity;
using CustomerService.Api.Endpoints;
using CustomerService.Application;
using CustomerService.Application.ClinicalRecords;
using CustomerService.Application.Patients;
using CustomerService.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using NSubstitute;
using Xunit;

namespace CustomerService.Tests;

/// <summary>
/// Kiểm thử Production / AllowPlaceholderHeaderFallback=false lockdown tại các endpoint CustomerService.
/// </summary>
public sealed class CustomerLockdownTests
{
    private const string SigningKey = "clinic-saas-customer-lockdown-test-key-32-bytes!";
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

        using var patientsReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients");
        patientsReq.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        patientsReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        using var patientsRes = await fixture.Client.SendAsync(patientsReq);
        Assert.Equal(HttpStatusCode.Unauthorized, patientsRes.StatusCode);

        using var recordsReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records");
        recordsReq.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        recordsReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        using var recordsRes = await fixture.Client.SendAsync(recordsReq);
        Assert.Equal(HttpStatusCode.Unauthorized, recordsRes.StatusCode);

        using var portalReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/lab-results");
        portalReq.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        portalReq.Headers.Add("X-Clinic-Role", RoleNames.Patient);
        using var portalRes = await fixture.Client.SendAsync(portalReq);
        Assert.Equal(HttpStatusCode.Unauthorized, portalRes.StatusCode);
    }

    [Fact]
    public async Task Endpoints_InLockdown_EnforceJwtRolesAndPatientScopeAndAllowInternalResolve()
    {
        await using var fixture = await CreateFixtureAsync(Environments.Production, allowFallback: false);
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var otherPatientId = Guid.NewGuid();

        fixture.PatientRepository.GetByIdAsync(tenantId, patientId).Returns(new PatientEntity
        {
            Id = patientId,
            TenantId = tenantId,
            FullName = "Nguyen An",
            Email = "an@clinic.vn",
            Status = "active"
        });
        fixture.PatientRepository.FindByEmailAsync(tenantId, "an@clinic.vn").Returns(new PatientEntity
        {
            Id = patientId,
            TenantId = tenantId,
            FullName = "Nguyen An",
            Email = "an@clinic.vn",
            Status = "active"
        });

        var clinicJwt = CreateSignedJwt(tenantId, RoleNames.ClinicAdmin);
        var ownerJwt = CreateSignedJwt(tenantId, RoleNames.OwnerSuperAdmin);
        var patientJwt = CreateSignedJwt(tenantId, RoleNames.Patient, patientId);

        // Clinic admin valid JWT passes
        using var clinicReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients");
        clinicReq.Headers.Add("Authorization", $"Bearer {clinicJwt}");
        Assert.Equal(HttpStatusCode.OK, (await fixture.Client.SendAsync(clinicReq)).StatusCode);

        using var recordsReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records");
        recordsReq.Headers.Add("Authorization", $"Bearer {clinicJwt}");
        Assert.Equal(HttpStatusCode.OK, (await fixture.Client.SendAsync(recordsReq)).StatusCode);

        // Wrong roles (owner or patient) get 403 on clinic-admin endpoints
        using var ownerOnPatientsReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients");
        ownerOnPatientsReq.Headers.Add("Authorization", $"Bearer {ownerJwt}");
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Client.SendAsync(ownerOnPatientsReq)).StatusCode);

        using var patientOnRecordsReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records");
        patientOnRecordsReq.Headers.Add("Authorization", $"Bearer {patientJwt}");
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Client.SendAsync(patientOnRecordsReq)).StatusCode);

        // Patient JWT matching patient_id passes portal route; mismatched patient_id gets 403
        using var ownPortalReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/lab-results");
        ownPortalReq.Headers.Add("Authorization", $"Bearer {patientJwt}");
        Assert.Equal(HttpStatusCode.OK, (await fixture.Client.SendAsync(ownPortalReq)).StatusCode);

        using var crossPortalReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{otherPatientId}/lab-results");
        crossPortalReq.Headers.Add("Authorization", $"Bearer {patientJwt}");
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Client.SendAsync(crossPortalReq)).StatusCode);

        // Internal service-to-service resolve-for-account works with X-Tenant-Id in lockdown
        using var resolveReq = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients/resolve-for-account")
        {
            Content = JsonContent.Create(new ResolvePatientForAccountRequest("Nguyen An", "an@clinic.vn", "0901234567"))
        };
        resolveReq.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        using var resolveRes = await fixture.Client.SendAsync(resolveReq);
        Assert.Equal(HttpStatusCode.OK, resolveRes.StatusCode);

        // Patient JWT cannot call internal resolve-for-account
        using var patientResolveReq = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients/resolve-for-account")
        {
            Content = JsonContent.Create(new ResolvePatientForAccountRequest("Nguyen An", "an@clinic.vn", "0901234567"))
        };
        patientResolveReq.Headers.Add("Authorization", $"Bearer {patientJwt}");
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Client.SendAsync(patientResolveReq)).StatusCode);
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
        var patientRepo = Substitute.For<IPatientRepository>();
        var clinicalRepo = Substitute.For<IClinicalRecordRepository>();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(patientRepo);
        builder.Services.AddSingleton(clinicalRepo);
        builder.Services.AddScoped<CustomerHandler>();
        builder.Services.AddScoped<ClinicalRecordHandler>();

        var app = builder.Build();
        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapCustomerEndpoints();
        app.MapClinicalRecordEndpoints();
        await app.StartAsync();

        return new Fixture(app, app.GetTestClient(), patientRepo, clinicalRepo);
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
        IPatientRepository PatientRepository,
        IClinicalRecordRepository ClinicalRecordRepository) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
