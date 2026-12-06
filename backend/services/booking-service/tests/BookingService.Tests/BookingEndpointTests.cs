using System.Net;
using System.Net.Http.Json;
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
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

namespace BookingService.Tests;

/// <summary>
/// Contract test HTTP boundary cho Booking Service endpoints.
/// </summary>
public sealed class BookingEndpointTests
{
    [Fact]
    public void MapBookingEndpoints_RegistersTenantScopedClinicAdminMetadata()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(Substitute.For<IAppointmentRepository>());
        builder.Services.AddScoped<BookingHandler>();
        var app = builder.Build();

        app.MapBookingEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .ToArray();
        var expectedRoutes = new (string Method, string Route)[]
        {
            ("GET", "/api/tenants/{tenantId:guid}/appointments/"),
            ("GET", "/api/tenants/{tenantId:guid}/appointments/{appointmentId:guid}"),
            ("GET", "/api/tenants/{tenantId:guid}/appointments/{appointmentId:guid}/status-audit"),
            ("POST", "/api/tenants/{tenantId:guid}/appointments/"),
            ("PATCH", "/api/tenants/{tenantId:guid}/appointments/{appointmentId:guid}/status"),
            ("GET", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments/"),
            ("GET", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments/{appointmentId:guid}"),
            ("GET", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments/actions"),
            ("POST", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments/{appointmentId:guid}/actions"),
            ("GET", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments/rebook-requests"),
            ("POST", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments/{appointmentId:guid}/rebook-requests")
        };

        foreach (var (method, route) in expectedRoutes)
        {
            var endpoint = Assert.Single(
                endpoints,
                candidate => candidate.RoutePattern.RawText == route
                    && candidate.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains(method) == true);
            var roleMetadata = endpoint.Metadata.GetMetadata<RequiredRoleMetadata>();
            var scopeMetadata = endpoint.Metadata.GetMetadata<TenantScopeMetadata>();

            Assert.NotNull(roleMetadata);
            Assert.Contains(RoleNames.ClinicAdmin, roleMetadata.Roles);
            Assert.NotNull(scopeMetadata);
            Assert.Equal(TenantEndpointScope.Tenant, scopeMetadata.Scope);
        }
    }

    [Fact]
    public async Task BookingRoute_MissingTenantHeader_ReturnsBadRequestWithoutRepository()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/tenants/{tenantId}/appointments/");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.AppointmentRepository.DidNotReceive().ListByDateAsync(Arg.Any<Guid>(), Arg.Any<DateOnly>());
    }

    [Fact]
    public async Task BookingRoute_TenantHeaderMismatch_ReturnsForbiddenWithoutRepository()
    {
        await using var fixture = await CreateFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{routeTenantId}/appointments/");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await fixture.AppointmentRepository.DidNotReceive().ListByDateAsync(Arg.Any<Guid>(), Arg.Any<DateOnly>());
    }

    [Fact]
    public async Task BookingRoute_WrongClinicRoleHeader_ReturnsForbiddenWithoutRepository()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments/");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await fixture.AppointmentRepository.DidNotReceive().ListByDateAsync(Arg.Any<Guid>(), Arg.Any<DateOnly>());
    }

    [Fact]
    public async Task BookingRoute_ValidTenantHeader_ReturnsAppointments()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        fixture.AppointmentRepository.ListByDateAsync(tenantId, Arg.Any<DateOnly>()).Returns(
        [
            new AppointmentEntity
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PatientName = "Nguyen Van A",
                Status = "confirmed"
            }
        ]);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments/");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<AppointmentListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Single(body.Items);
        await fixture.AppointmentRepository.Received(1).ListByDateAsync(tenantId, Arg.Any<DateOnly>());
    }

    [Fact]
    public async Task BookingRoute_FromToQuery_ReturnsRangeAppointments()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var from = new DateOnly(2026, 5, 12);
        var to = new DateOnly(2026, 5, 18);
        fixture.AppointmentRepository.ListByDateRangeAsync(tenantId, from, to).Returns(
        [
            new AppointmentEntity
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PatientName = "Tran Thi B",
                Date = to,
                Status = "confirmed"
            }
        ]);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments/?from=2026-05-12&to=2026-05-18");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<AppointmentListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Single(body.Items);
        await fixture.AppointmentRepository.Received(1).ListByDateRangeAsync(tenantId, from, to);
    }

    [Fact]
    public async Task BookingRoute_FilterQuery_ForwardsServerSideFilters()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var from = new DateOnly(2026, 5, 12);
        var to = new DateOnly(2026, 5, 18);
        var staffId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        fixture.AppointmentRepository.ListByDateRangeAsync(
            tenantId,
            from,
            to,
            Arg.Is<AppointmentListFilter>(filter =>
                filter.StaffId == staffId
                && filter.ServiceId == serviceId
                && filter.Status == "confirmed"))
            .Returns(
            [
                new AppointmentEntity
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PatientName = "Le Van C",
                    Date = to,
                    Status = "confirmed",
                    StaffId = staffId,
                    ServiceId = serviceId
                }
            ]);
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/appointments/?from=2026-05-12&to=2026-05-18&staffId={staffId}&serviceId={serviceId}&status=confirmed");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<AppointmentListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Single(body.Items);
        await fixture.AppointmentRepository.Received(1).ListByDateRangeAsync(
            tenantId,
            from,
            to,
            Arg.Is<AppointmentListFilter>(filter =>
                filter.StaffId == staffId
                && filter.ServiceId == serviceId
                && filter.Status == "confirmed"));
    }

    [Fact]
    public async Task BookingRoute_InvalidStatusFilter_ReturnsBadRequestWithoutRepository()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/appointments/?from=2026-05-12&to=2026-05-18&status=archived");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.AppointmentRepository.DidNotReceive()
            .ListByDateRangeAsync(
                Arg.Any<Guid>(),
                Arg.Any<DateOnly>(),
                Arg.Any<DateOnly>(),
                Arg.Any<AppointmentListFilter>());
    }

    [Fact]
    public async Task BookingRoute_InvalidRange_ReturnsBadRequestWithoutRepository()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments/?from=2026-05-18&to=2026-05-12");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.AppointmentRepository.DidNotReceive()
            .ListByDateRangeAsync(Arg.Any<Guid>(), Arg.Any<DateOnly>(), Arg.Any<DateOnly>());
    }

    [Fact]
    public async Task BookingRoute_CreateAppointmentStaffConflict_ReturnsBadRequestWithoutInsert()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        var date = new DateOnly(2026, 5, 18);
        var startTime = new TimeOnly(8, 45);
        var endTime = new TimeOnly(9, 15);
        fixture.AppointmentRepository.HasStaffTimeConflictAsync(tenantId, staffId, date, startTime, endTime).Returns(true);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/appointments/")
        {
            Content = JsonContent.Create(new CreateAppointmentRequest(
                "Tran B",
                "0901234567",
                Guid.NewGuid(),
                "Kham tong quat",
                staffId,
                "BS. Lan",
                date,
                startTime,
                endTime,
                "online",
                "Tai kham"))
        };
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.AppointmentRepository.DidNotReceive().InsertAsync(Arg.Any<AppointmentEntity>());
    }

    [Fact]
    public async Task BookingRoute_UpdateStatusMissingAuditReason_ReturnsBadRequestWithoutRepositoryUpdate()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        fixture.AppointmentRepository.GetByIdAsync(tenantId, appointmentId).Returns(
            new AppointmentEntity { Id = appointmentId, TenantId = tenantId, Status = "confirmed" });
        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/tenants/{tenantId}/appointments/{appointmentId}/status")
        {
            Content = JsonContent.Create(new { status = "completed" })
        };
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.AppointmentRepository.DidNotReceive()
            .UpdateStatusAsync(Arg.Any<AppointmentEntity>(), Arg.Any<AppointmentStatusAuditEntry>());
    }

    [Fact]
    public async Task BookingRoute_StatusAudit_ReturnsTenantScopedAuditRows()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        fixture.AppointmentRepository.ListAppointmentStatusAuditAsync(tenantId, appointmentId, 50).Returns(
        [
            new AppointmentStatusAuditEntry(
                Guid.NewGuid(),
                tenantId,
                appointmentId,
                "confirmed",
                "completed",
                "clinic-admin",
                "clinic-admin.status-update",
                DateTime.UtcNow)
        ]);
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/appointments/{appointmentId}/status-audit?limit=200");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<AppointmentStatusAuditListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Single(body.Items);
        Assert.Equal("completed", body.Items[0].NewStatus);
        await fixture.AppointmentRepository.Received(1).ListAppointmentStatusAuditAsync(tenantId, appointmentId, 50);
    }

    private static async Task<BookingFixture> CreateFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        var appointmentRepository = Substitute.For<IAppointmentRepository>();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(appointmentRepository);
        builder.Services.AddScoped<BookingHandler>();
        var app = builder.Build();

        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapBookingEndpoints();

        await app.StartAsync();

        return new BookingFixture(app, app.GetTestClient(), appointmentRepository);
    }

    private sealed record AppointmentListResponse(IReadOnlyList<AppointmentEntity> Items, int Total);

    private sealed record AppointmentStatusAuditListResponse(IReadOnlyList<AppointmentStatusAuditEntry> Items, int Total);

    private sealed record BookingFixture(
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
