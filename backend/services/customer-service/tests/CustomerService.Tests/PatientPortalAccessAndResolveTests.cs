using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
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
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

namespace CustomerService.Tests;

/// <summary>
/// Kiểm tra `resolve-for-account` và guard cách ly `RoleNames.Patient` trong Customer Service.
/// </summary>
public sealed class PatientPortalAccessAndResolveTests
{
    [Fact]
    public async Task ResolveForAccount_NewAndExistingEmail_CreatesOnceThenReuses()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var existingPatientId = Guid.NewGuid();

        fixture.PatientRepository.FindByEmailAsync(tenantId, "new@clinic.vn").Returns((PatientEntity?)null);
        fixture.PatientRepository.FindByEmailAsync(tenantId, "old@clinic.vn").Returns(new PatientEntity
        {
            Id = existingPatientId,
            TenantId = tenantId,
            FullName = "Old Patient",
            Email = "old@clinic.vn",
            Status = "active"
        });

        using var createReq = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients/resolve-for-account")
        {
            Content = JsonContent.Create(new ResolvePatientForAccountRequest("New Patient", "New@Clinic.vn", "0901112223"))
        };
        createReq.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        using var createRes = await fixture.Client.SendAsync(createReq);
        var createBody = await createRes.Content.ReadFromJsonAsync<ResolvePatientForAccountResponse>();

        Assert.Equal(HttpStatusCode.OK, createRes.StatusCode);
        Assert.NotNull(createBody);
        Assert.True(createBody!.Created);
        Assert.NotEqual(Guid.Empty, createBody.PatientId);
        await fixture.PatientRepository.Received(1).InsertAsync(Arg.Is<PatientEntity>(p =>
            p.TenantId == tenantId && p.Email == "new@clinic.vn"));

        using var reuseReq = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients/resolve-for-account")
        {
            Content = JsonContent.Create(new ResolvePatientForAccountRequest("Old Patient", "old@clinic.vn", null))
        };
        reuseReq.Headers.Add("X-Tenant-Id", tenantId.ToString("D"));
        using var reuseRes = await fixture.Client.SendAsync(reuseReq);
        var reuseBody = await reuseRes.Content.ReadFromJsonAsync<ResolvePatientForAccountResponse>();

        Assert.Equal(HttpStatusCode.OK, reuseRes.StatusCode);
        Assert.NotNull(reuseBody);
        Assert.False(reuseBody!.Created);
        Assert.Equal(existingPatientId, reuseBody.PatientId);
    }

    [Fact]
    public async Task PatientRole_ClinicAdminRoutesAndResolveForAccount_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var jwt = CreateJwt(tenantId, patientId, RoleNames.Patient);

        var blockedPaths = new (HttpMethod Method, string Path)[]
        {
            (HttpMethod.Get, $"/api/tenants/{tenantId}/patients/"),
            (HttpMethod.Post, $"/api/tenants/{tenantId}/patients/"),
            (HttpMethod.Post, $"/api/tenants/{tenantId}/patients/resolve-for-account"),
            (HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}"),
            (HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/insurance"),
            (HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records/")
        };

        foreach (var (method, path) in blockedPaths)
        {
            using var req = new HttpRequestMessage(method, path);
            req.Headers.Add("Authorization", $"Bearer {jwt}");
            if (method != HttpMethod.Get)
            {
                req.Content = JsonContent.Create(new { email = "a@b.vn", fullName = "A" });
            }

            using var res = await fixture.Client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        }
    }

    [Fact]
    public async Task PatientRole_PortalRoutes_AllowsOwnPatientAndBlocksOtherPatient()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var ownPatientId = Guid.NewGuid();
        var otherPatientId = Guid.NewGuid();
        var jwt = CreateJwt(tenantId, ownPatientId, RoleNames.Patient);

        fixture.PatientRepository.GetByIdAsync(tenantId, ownPatientId).Returns(new PatientEntity
        {
            Id = ownPatientId,
            TenantId = tenantId,
            FullName = "Own Patient",
            Status = "active"
        });
        fixture.PatientRepository.ListPatientLabResultsAsync(tenantId, ownPatientId, 20).Returns([]);

        using var ownReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{ownPatientId}/lab-results");
        ownReq.Headers.Add("Authorization", $"Bearer {jwt}");
        using var ownRes = await fixture.Client.SendAsync(ownReq);
        Assert.Equal(HttpStatusCode.OK, ownRes.StatusCode);

        using var otherReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{otherPatientId}/lab-results");
        otherReq.Headers.Add("Authorization", $"Bearer {jwt}");
        using var otherRes = await fixture.Client.SendAsync(otherReq);
        Assert.Equal(HttpStatusCode.Forbidden, otherRes.StatusCode);

        using var spoofReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{otherPatientId}/lab-results");
        spoofReq.Headers.Add("Authorization", $"Bearer {jwt}");
        spoofReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        using var spoofRes = await fixture.Client.SendAsync(spoofReq);
        Assert.Equal(HttpStatusCode.Forbidden, spoofRes.StatusCode);
    }

    private static string CreateJwt(Guid tenantId, Guid patientId, string role)
    {
        var header = EncodeBase64Url("{\"alg\":\"none\",\"typ\":\"JWT\"}");
        var payload = EncodeBase64Url(JsonSerializer.Serialize(new
        {
            sub = Guid.NewGuid().ToString("D"),
            tenant_id = tenantId.ToString("D"),
            patient_id = patientId.ToString("D"),
            role,
            email = "patient@clinic.vn"
        }));
        return $"{header}.{payload}.sig";
    }

    private static string EncodeBase64Url(string value)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static async Task<Fixture> CreateFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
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

        return new Fixture(app, app.GetTestClient(), patientRepo);
    }

    private sealed record Fixture(
        WebApplication App,
        HttpClient Client,
        IPatientRepository PatientRepository) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
