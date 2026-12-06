using System.Net;
using System.Net.Http.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Booking;
using ApiGateway.Application.Catalog;
using ApiGateway.Application.Customer;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Test HTTP boundary cho gateway Catalog/Booking tenant-scoped routes.
/// </summary>
public sealed class ClinicOperationsGatewayEndpointTests
{
    [Fact]
    public void MapClinicOperationRoutes_RegistersClinicAdminTenantMetadata()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.Services.AddSingleton<ICatalogServiceClient, RecordingCatalogServiceClient>();
        builder.Services.AddSingleton<IBookingServiceClient, RecordingBookingServiceClient>();
        builder.Services.AddSingleton<ICustomerServiceClient, RecordingCustomerServiceClient>();
        var app = builder.Build();

        app.MapCatalogGatewayEndpoints();
        app.MapBookingGatewayEndpoints();
        app.MapCustomerGatewayEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .ToArray();
        var expectedRoutes = new (string Method, string Route)[]
        {
            ("GET", "/api/tenants/{tenantId:guid}/catalog/services"),
            ("POST", "/api/tenants/{tenantId:guid}/catalog/services"),
            ("PUT", "/api/tenants/{tenantId:guid}/catalog/services/{serviceId:guid}"),
            ("GET", "/api/tenants/{tenantId:guid}/catalog/staff"),
            ("POST", "/api/tenants/{tenantId:guid}/catalog/staff"),
            ("PUT", "/api/tenants/{tenantId:guid}/catalog/staff/{staffId:guid}"),
            ("PUT", "/api/tenants/{tenantId:guid}/catalog/staff/{staffId:guid}/schedule"),
            ("GET", "/api/tenants/{tenantId:guid}/appointments/"),
            ("POST", "/api/tenants/{tenantId:guid}/appointments/"),
            ("PATCH", "/api/tenants/{tenantId:guid}/appointments/{appointmentId:guid}/status"),
            ("GET", "/api/tenants/{tenantId:guid}/appointments/{appointmentId:guid}/status-audit"),
            ("GET", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments/"),
            ("GET", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments/{appointmentId:guid}"),
            ("GET", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments/actions"),
            ("POST", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments/{appointmentId:guid}/actions"),
            ("GET", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments/rebook-requests"),
            ("POST", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments/{appointmentId:guid}/rebook-requests"),
            ("GET", "/api/tenants/{tenantId:guid}/patients/"),
            ("GET", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}"),
            ("POST", "/api/tenants/{tenantId:guid}/patients/"),
            ("PUT", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}"),
            ("PUT", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/insurance"),
            ("PUT", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/emergency-contact"),
            ("PUT", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/medical-background"),
            ("GET", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/portal-actions"),
            ("POST", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/portal-actions"),
            ("PUT", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/messages/{threadId:guid}/read"),
            ("POST", "/api/tenants/{tenantId:guid}/patients/{patientId:guid}/messages/{threadId:guid}/messages")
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
    public async Task CatalogRoute_TenantHeaderMismatch_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{routeTenantId}/catalog/services");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.CatalogClient.InvocationCount);
    }

    [Fact]
    public async Task BookingRoute_WrongClinicRoleHeader_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments/");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.BookingClient.InvocationCount);
    }

    [Fact]
    public async Task CustomerRoute_WrongClinicRoleHeader_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/?query=nguyen&status=active&lastVisit=recent");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.CustomerClient.InvocationCount);
    }

    [Fact]
    public async Task CustomerRoute_MissingClinicRoleHeader_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/?query=nguyen&status=active&lastVisit=recent");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.CustomerClient.InvocationCount);
    }

    [Fact]
    public async Task CustomerRoute_TenantHeaderMismatch_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{routeTenantId}/patients/");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.CustomerClient.InvocationCount);
    }

    [Fact]
    public async Task CustomerRoute_ValidTenantHeader_ForwardsToCustomerService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/?query=nguyen&status=active&lastVisit=recent");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-customer");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.CustomerClient.InvocationCount);
        Assert.Equal("corr-customer", fixture.CustomerClient.LastCorrelationId);
        Assert.Equal("nguyen", fixture.CustomerClient.LastQuery);
        Assert.Equal("active", fixture.CustomerClient.LastStatus);
        Assert.Equal("recent", fixture.CustomerClient.LastLastVisit);
    }

    [Fact]
    public async Task CustomerUpdatePatientRoute_ValidTenantHeader_ForwardsToCustomerService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-customer-update");
        request.Content = JsonContent.Create(new
        {
            fullName = "Tran B",
            gender = "female",
            dateOfBirth = new DateOnly(1990, 5, 15),
            phone = "0901234567",
            email = "b@email.com",
            address = "123 ABC",
            status = "inactive"
        });

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(patientId, fixture.CustomerClient.LastPatientId);
        Assert.Equal(1, fixture.CustomerClient.InvocationCount);
        Assert.Equal("corr-customer-update", fixture.CustomerClient.LastCorrelationId);
    }

    [Fact]
    public async Task CustomerUpdatePatientInsuranceRoute_ValidTenantHeader_ForwardsToCustomerService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/insurance");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-customer-insurance");
        request.Content = JsonContent.Create(new
        {
            provider = "BHYT",
            policyCode = "HS-123",
            expiresAt = new DateOnly(2027, 12, 31),
            plan = "Goi tieu chuan",
            verifyStatus = "verified"
        });

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(patientId, fixture.CustomerClient.LastPatientId);
        Assert.Equal(1, fixture.CustomerClient.InvocationCount);
        Assert.Equal("corr-customer-insurance", fixture.CustomerClient.LastCorrelationId);
    }

    [Fact]
    public async Task CustomerUpdatePatientEmergencyContactRoute_ValidTenantHeader_ForwardsToCustomerService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/emergency-contact");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-customer-emergency");
        request.Content = JsonContent.Create(new
        {
            name = "Nguyen Minh Anh",
            relationship = "Nguoi than",
            phone = "0901000222"
        });

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(patientId, fixture.CustomerClient.LastPatientId);
        Assert.Equal(1, fixture.CustomerClient.InvocationCount);
        Assert.Equal("corr-customer-emergency", fixture.CustomerClient.LastCorrelationId);
    }

    [Fact]
    public async Task CustomerUpdatePatientMedicalBackgroundRoute_ValidTenantHeader_ForwardsToCustomerService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/medical-background");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-customer-medical");
        request.Content = JsonContent.Create(new
        {
            medicalHistoryChronic = "Tang huyet ap",
            allergyDrug = "Penicillin"
        });

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(patientId, fixture.CustomerClient.LastPatientId);
        Assert.Equal(1, fixture.CustomerClient.InvocationCount);
        Assert.Equal("corr-customer-medical", fixture.CustomerClient.LastCorrelationId);
    }

    [Fact]
    public async Task CustomerRegisterPatientPortalActionRoute_ValidTenantHeader_ForwardsToCustomerService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients/{patientId}/portal-actions");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-customer-portal-action");
        request.Content = JsonContent.Create(new
        {
            actionType = "mark-read",
            surface = "lab-results",
            targetId = "lab-cbc-20260510",
            auditReason = "Benh nhan xem ket qua"
        });

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(patientId, fixture.CustomerClient.LastPatientId);
        Assert.Equal(1, fixture.CustomerClient.InvocationCount);
        Assert.Equal("corr-customer-portal-action", fixture.CustomerClient.LastCorrelationId);
    }

    /// <summary>
    /// Xác nhận GET route audit đọc hồ sơ PII của bệnh nhân forward đúng tenant và correlation ID sang CustomerService.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra response và telemetry forward.</returns>
    [Fact]
    public async Task CustomerListPatientProfileAccessesRoute_ValidTenantHeader_ForwardsToCustomerService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/patients/{patientId}/profile-accesses?limit=10");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-customer-profile-access-list");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(patientId, fixture.CustomerClient.LastPatientId);
        Assert.Equal(1, fixture.CustomerClient.InvocationCount);
        Assert.Equal("corr-customer-profile-access-list", fixture.CustomerClient.LastCorrelationId);
    }

    /// <summary>
    /// Xác nhận POST route ghi nhận audit đọc hồ sơ PII của bệnh nhân forward đúng tenant và correlation ID sang CustomerService.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra response và telemetry forward.</returns>
    [Fact]
    public async Task CustomerRegisterPatientProfileAccessRoute_ValidTenantHeader_ForwardsToCustomerService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/patients/{patientId}/profile-accesses");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-customer-profile-access-register");
        request.Content = JsonContent.Create(new
        {
            surface = "patient-detail",
            auditReason = "Bac si kiem tra ho so benh nhan"
        });

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(patientId, fixture.CustomerClient.LastPatientId);
        Assert.Equal(1, fixture.CustomerClient.InvocationCount);
        Assert.Equal("corr-customer-profile-access-register", fixture.CustomerClient.LastCorrelationId);
    }

    [Fact]
    public async Task CustomerMarkPatientMessageThreadReadRoute_ValidTenantHeader_ForwardsToCustomerService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var threadId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/messages/{threadId}/read");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-customer-message-read");
        request.Content = JsonContent.Create(new
        {
            auditReason = "Benh nhan da doc tin nhan"
        });

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(patientId, fixture.CustomerClient.LastPatientId);
        Assert.Equal(threadId, fixture.CustomerClient.LastThreadId);
        Assert.Equal(1, fixture.CustomerClient.InvocationCount);
        Assert.Equal("corr-customer-message-read", fixture.CustomerClient.LastCorrelationId);
    }

    [Fact]
    public async Task CatalogRoute_ValidTenantHeader_ForwardsToCatalogService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/catalog/services");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-catalog");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.CatalogClient.InvocationCount);
        Assert.Equal("corr-catalog", fixture.CatalogClient.LastCorrelationId);
    }

    [Fact]
    public async Task CatalogUpdateServiceRoute_ValidTenantHeader_ForwardsToCatalogService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/catalog/services/{serviceId}");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-catalog-update");
        request.Content = JsonContent.Create(new
        {
            name = "Kham moi",
            category = "general",
            description = "Mo ta",
            durationMinutes = 30,
            price = 100000,
            currency = "VND",
            status = "inactive"
        });

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.CatalogClient.InvocationCount);
        Assert.Equal("corr-catalog-update", fixture.CatalogClient.LastCorrelationId);
    }

    [Fact]
    public async Task CatalogUpdateStaffRoute_ValidTenantHeader_ForwardsToCatalogService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/catalog/staff/{staffId}");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-staff-update");
        request.Content = JsonContent.Create(new
        {
            fullName = "BS. Moi",
            role = "doctor",
            specialization = "Noi tong quat",
            phone = "0901999888",
            email = "new@clinic.local",
            status = "on_leave"
        });

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.CatalogClient.InvocationCount);
        Assert.Equal("corr-staff-update", fixture.CatalogClient.LastCorrelationId);
    }

    [Fact]
    public async Task CatalogUpdateStaffScheduleRoute_ValidTenantHeader_ForwardsToCatalogService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/catalog/staff/{staffId}/schedule");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-staff-schedule");
        request.Content = JsonContent.Create(new
        {
            schedule = new[]
            {
                new { dayOfWeek = 1, startTime = "08:00", endTime = "12:00", isAvailable = true }
            },
            assignedServices = new[] { Guid.NewGuid() }
        });

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.CatalogClient.InvocationCount);
        Assert.Equal("corr-staff-schedule", fixture.CatalogClient.LastCorrelationId);
    }

    [Fact]
    public async Task BookingRoute_ValidTenantHeader_ForwardsToBookingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments/");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.BookingClient.InvocationCount);
    }

    [Fact]
    public async Task BookingRoute_FromToQuery_ForwardsRangeToBookingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments/?from=2026-05-12&to=2026-05-18");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.BookingClient.InvocationCount);
        Assert.Null(fixture.BookingClient.LastDate);
        Assert.Equal("2026-05-12", fixture.BookingClient.LastFrom);
        Assert.Equal("2026-05-18", fixture.BookingClient.LastTo);
    }

    [Fact]
    public async Task BookingRoute_FilterQuery_ForwardsFiltersToBookingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/appointments/?from=2026-05-12&to=2026-05-18&staffId={staffId}&serviceId={serviceId}&status=confirmed");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.BookingClient.InvocationCount);
        Assert.Equal("2026-05-12", fixture.BookingClient.LastFrom);
        Assert.Equal("2026-05-18", fixture.BookingClient.LastTo);
        Assert.Equal(staffId.ToString(), fixture.BookingClient.LastStaffId);
        Assert.Equal(serviceId.ToString(), fixture.BookingClient.LastServiceId);
        Assert.Equal("confirmed", fixture.BookingClient.LastStatus);
    }

    [Fact]
    public async Task BookingRoute_StatusAudit_ForwardsToBookingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/appointments/{appointmentId}/status-audit?limit=7");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.BookingClient.InvocationCount);
        Assert.Equal(appointmentId, fixture.BookingClient.LastAppointmentId);
        Assert.Equal(7, fixture.BookingClient.LastLimit);
    }

    [Fact]
    public async Task BookingRoute_InvalidRange_ReturnsBadRequestWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments/?from=2026-05-18&to=2026-05-12");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, fixture.BookingClient.InvocationCount);
    }

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        var catalogClient = new RecordingCatalogServiceClient();
        var bookingClient = new RecordingBookingServiceClient();
        var customerClient = new RecordingCustomerServiceClient();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(catalogClient);
        builder.Services.AddSingleton<ICatalogServiceClient>(provider =>
            provider.GetRequiredService<RecordingCatalogServiceClient>());
        builder.Services.AddSingleton(bookingClient);
        builder.Services.AddSingleton<IBookingServiceClient>(provider =>
            provider.GetRequiredService<RecordingBookingServiceClient>());
        builder.Services.AddSingleton(customerClient);
        builder.Services.AddSingleton<ICustomerServiceClient>(provider =>
            provider.GetRequiredService<RecordingCustomerServiceClient>());
        var app = builder.Build();

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapCatalogGatewayEndpoints();
        app.MapBookingGatewayEndpoints();
        app.MapCustomerGatewayEndpoints();

        await app.StartAsync();

        return new GatewayFixture(app, app.GetTestClient(), catalogClient, bookingClient, customerClient);
    }

    private sealed class RecordingCatalogServiceClient : ICatalogServiceClient
    {
        public int InvocationCount { get; private set; }
        public string? LastCorrelationId { get; private set; }

        public Task<HttpResponseMessage> ListServicesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> GetServiceAsync(Guid tenantId, Guid serviceId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes service list.");

        public Task<HttpResponseMessage> CreateServiceAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes service list.");

        public Task<HttpResponseMessage> UpdateServiceAsync(Guid tenantId, Guid serviceId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> ListStaffAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes service list.");

        public Task<HttpResponseMessage> GetStaffAsync(Guid tenantId, Guid staffId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes service list.");

        public Task<HttpResponseMessage> CreateStaffAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes service list.");

        public Task<HttpResponseMessage> UpdateStaffAsync(Guid tenantId, Guid staffId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> UpdateStaffScheduleAsync(Guid tenantId, Guid staffId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }
    }

    private sealed class RecordingBookingServiceClient : IBookingServiceClient
    {
        public int InvocationCount { get; private set; }
        public string? LastDate { get; private set; }
        public string? LastFrom { get; private set; }
        public string? LastTo { get; private set; }
        public string? LastStaffId { get; private set; }
        public string? LastServiceId { get; private set; }
        public string? LastStatus { get; private set; }
        public Guid? LastAppointmentId { get; private set; }
        public int? LastLimit { get; private set; }
        public string? LastCorrelationId { get; private set; }

        public Task<HttpResponseMessage> ListAppointmentsAsync(
            Guid tenantId,
            string? date,
            string? from,
            string? to,
            string? staffId,
            string? serviceId,
            string? status,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastDate = date;
            LastFrom = from;
            LastTo = to;
            LastStaffId = staffId;
            LastServiceId = serviceId;
            LastStatus = status;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> GetAppointmentAsync(Guid tenantId, Guid appointmentId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes appointment list.");

        public Task<HttpResponseMessage> ListAppointmentStatusAuditAsync(Guid tenantId, Guid appointmentId, int? limit, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastAppointmentId = appointmentId;
            LastLimit = limit;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> ListPatientAppointmentsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> GetPatientAppointmentAsync(Guid tenantId, Guid patientId, Guid appointmentId, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> ListPatientAppointmentActionsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> RegisterPatientAppointmentActionAsync(Guid tenantId, Guid patientId, Guid appointmentId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> ListPatientAppointmentRebookRequestsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> RegisterPatientAppointmentRebookRequestAsync(Guid tenantId, Guid patientId, Guid appointmentId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> CreateAppointmentAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes appointment list.");

        public Task<HttpResponseMessage> CreatePublicAppointmentAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes appointment list.");

        public Task<HttpResponseMessage> UpdateAppointmentStatusAsync(Guid tenantId, Guid appointmentId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes appointment list.");
    }

    private sealed class RecordingCustomerServiceClient : ICustomerServiceClient
    {
        public int InvocationCount { get; private set; }
        public string? LastCorrelationId { get; private set; }
        public string? LastQuery { get; private set; }
        public string? LastStatus { get; private set; }
        public string? LastLastVisit { get; private set; }
        public Guid? LastPatientId { get; private set; }
        public Guid? LastThreadId { get; private set; }

        public Task<HttpResponseMessage> ListPatientsAsync(
            Guid tenantId,
            string? correlationId,
            CancellationToken cancellationToken,
            string? query = null,
            string? status = null,
            string? lastVisit = null)
        {
            InvocationCount++;
            LastCorrelationId = correlationId;
            LastQuery = query;
            LastStatus = status;
            LastLastVisit = lastVisit;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> GetPatientAsync(Guid tenantId, Guid patientId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes patient list.");

        public Task<HttpResponseMessage> ListPatientProfileAccessesAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> RegisterPatientProfileAccessAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> CreatePatientAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes patient list.");

        public Task<HttpResponseMessage> UpdatePatientAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> UpdatePatientInsuranceAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> UpdatePatientEmergencyContactAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> UpdatePatientMedicalBackgroundAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> ListPatientPortalActionsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> RegisterPatientPortalActionAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> ListPatientLabResultsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> GetPatientLabResultAsync(Guid tenantId, Guid patientId, Guid labResultId, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> MarkPatientLabResultReadAsync(Guid tenantId, Guid patientId, Guid labResultId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> ListPatientMessageThreadsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> GetPatientMessageThreadAsync(Guid tenantId, Guid patientId, Guid threadId, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastThreadId = threadId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> MarkPatientMessageThreadReadAsync(Guid tenantId, Guid patientId, Guid threadId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastThreadId = threadId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> SendPatientMessageAsync(Guid tenantId, Guid patientId, Guid threadId, Stream body, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPatientId = patientId;
            LastThreadId = threadId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = JsonContent.Create(new ForwardedResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> ListClinicalRecordsAsync(Guid tenantId, string? patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test does not invoke clinical records.");

        public Task<HttpResponseMessage> GetClinicalRecordAsync(Guid tenantId, Guid recordId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test does not invoke clinical records.");

        public Task<HttpResponseMessage> CreateClinicalRecordAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test does not invoke clinical records.");

        public Task<HttpResponseMessage> UpdateClinicalRecordAsync(Guid tenantId, Guid recordId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test does not invoke clinical records.");

        public Task<HttpResponseMessage> SignClinicalRecordAsync(Guid tenantId, Guid recordId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test does not invoke clinical records.");

        public Task<HttpResponseMessage> CreateClinicalPrescriptionAsync(Guid tenantId, Guid recordId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test does not invoke clinical records.");

        public Task<HttpResponseMessage> CreateClinicalRecordAttachmentAsync(Guid tenantId, Guid recordId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test does not invoke clinical records.");
    }

    private sealed record ForwardedResponse(Guid TenantId);

    private sealed record GatewayFixture(
        WebApplication App,
        HttpClient Client,
        RecordingCatalogServiceClient CatalogClient,
        RecordingBookingServiceClient BookingClient,
        RecordingCustomerServiceClient CustomerClient) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
