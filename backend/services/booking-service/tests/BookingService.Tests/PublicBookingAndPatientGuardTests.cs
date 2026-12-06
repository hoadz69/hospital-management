using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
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
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

namespace BookingService.Tests;

/// <summary>
/// Kiểm tra public anonymous booking route và guard cách ly `RoleNames.Patient` trong Booking Service.
/// </summary>
public sealed class PublicBookingAndPatientGuardTests
{
    [Fact]
    public async Task PublicCreateAppointment_Anonymous_CreatesAppointmentWithoutClinicAdminHeader()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        var staffId = Guid.NewGuid();

        using var response = await fixture.Client.PostAsJsonAsync(
            $"/api/public/tenants/{tenantId}/appointments",
            new CreateAppointmentRequest(
                "Nguyen Public",
                "0901234567",
                serviceId,
                "Kham tong quat",
                staffId,
                "BS. Lan",
                new DateOnly(2026, 6, 15),
                new TimeOnly(9, 0),
                new TimeOnly(9, 30),
                "",
                "Dat lich tu website cong khai"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<AppointmentEntity>();
        Assert.NotNull(created);
        Assert.Equal(tenantId, created!.TenantId);
        Assert.Equal("online", created.Source);
        await fixture.AppointmentRepository.Received(1).InsertAsync(Arg.Is<AppointmentEntity>(a =>
            a.TenantId == tenantId && a.PatientName == "Nguyen Public" && a.Source == "online"));
    }

    [Fact]
    public async Task PatientRole_ClinicAdminBookingRoutes_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var jwt = CreateJwt(tenantId, Guid.NewGuid(), RoleNames.Patient);

        using var listReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments/");
        listReq.Headers.Add("Authorization", $"Bearer {jwt}");
        using var listRes = await fixture.Client.SendAsync(listReq);
        Assert.Equal(HttpStatusCode.Forbidden, listRes.StatusCode);

        using var statusReq = new HttpRequestMessage(HttpMethod.Patch, $"/api/tenants/{tenantId}/appointments/{Guid.NewGuid()}/status")
        {
            Content = JsonContent.Create(new { status = "cancelled", auditReason = "test" })
        };
        statusReq.Headers.Add("Authorization", $"Bearer {jwt}");
        using var statusRes = await fixture.Client.SendAsync(statusReq);
        Assert.Equal(HttpStatusCode.Forbidden, statusRes.StatusCode);
    }

    [Fact]
    public async Task PatientRole_PatientPortalAppointments_AllowsOwnPatientAndBlocksCrossPatient()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var ownPatientId = Guid.NewGuid();
        var otherPatientId = Guid.NewGuid();
        var jwt = CreateJwt(tenantId, ownPatientId, RoleNames.Patient);

        fixture.AppointmentRepository.ListPatientAppointmentHistoryAsync(tenantId, ownPatientId, 20).Returns([]);

        using var ownReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{ownPatientId}/appointments/");
        ownReq.Headers.Add("Authorization", $"Bearer {jwt}");
        using var ownRes = await fixture.Client.SendAsync(ownReq);
        Assert.Equal(HttpStatusCode.OK, ownRes.StatusCode);

        using var otherReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{otherPatientId}/appointments/");
        otherReq.Headers.Add("Authorization", $"Bearer {jwt}");
        using var otherRes = await fixture.Client.SendAsync(otherReq);
        Assert.Equal(HttpStatusCode.Forbidden, otherRes.StatusCode);
    }

    private static string CreateJwt(Guid tenantId, Guid patientId, string role)
    {
        var header = EncodeBase64Url("{\"alg\":\"none\",\"typ\":\"JWT\"}");
        var payload = EncodeBase64Url(JsonSerializer.Serialize(new
        {
            sub = Guid.NewGuid().ToString("D"),
            tenant_id = tenantId.ToString("D"),
            patient_id = patientId.ToString("D"),
            role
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

    private sealed record Fixture(
        WebApplication App,
        HttpClient Client,
        IAppointmentRepository AppointmentRepository) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
