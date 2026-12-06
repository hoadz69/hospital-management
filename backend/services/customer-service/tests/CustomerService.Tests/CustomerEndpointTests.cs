using System.Net;
using System.Net.Http.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using CustomerService.Api.Endpoints;
using CustomerService.Application;
using CustomerService.Application.Patients;
using CustomerService.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

namespace CustomerService.Tests;

/// <summary>
/// Contract test HTTP boundary cho Customer Service endpoints.
/// </summary>
public sealed class CustomerEndpointTests
{
    [Fact]
    public void MapCustomerEndpoints_RegistersTenantScopedClinicAdminMetadata()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddScoped<CustomerHandler>();
        builder.Services.AddSingleton(Substitute.For<IPatientRepository>());
        var app = builder.Build();

        app.MapCustomerEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .ToArray();
        var expectedRoutes = new (string Method, string Route)[]
        {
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
    public async Task CustomerRoute_MissingTenantHeader_ReturnsBadRequestWithoutRepository()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/tenants/{tenantId}/patients/");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.PatientRepository.DidNotReceive().ListByTenantAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task CustomerRoute_TenantHeaderMismatch_ReturnsForbiddenWithoutRepository()
    {
        await using var fixture = await CreateFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{routeTenantId}/patients/");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await fixture.PatientRepository.DidNotReceive().ListByTenantAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task CustomerRoute_WrongClinicRoleHeader_ReturnsForbiddenWithoutRepository()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await fixture.PatientRepository.DidNotReceive().ListByTenantAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task CustomerRoute_ValidTenantHeader_ReturnsPatients()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        fixture.PatientRepository.ListByTenantAsync(tenantId, "nguyen", "active", "recent").Returns(
        [
            new PatientEntity
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                FullName = "Nguyen Van A",
                Status = "active"
            }
        ]);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/?query=nguyen&status=active&lastVisit=recent");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<PatientListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Single(body.Items);
        await fixture.PatientRepository.Received(1).ListByTenantAsync(tenantId, "nguyen", "active", "recent");
    }

    [Fact]
    public async Task UpdatePatientRoute_ValidTenantHeader_UpdatesPatient()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        fixture.PatientRepository.GetByIdAsync(tenantId, patientId).Returns(new PatientEntity
        {
            Id = patientId,
            TenantId = tenantId,
            FullName = "Cu",
            Gender = "other",
            DateOfBirth = new DateOnly(1980, 1, 1),
            Phone = "0900000000",
            Status = "active"
        });
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Content = JsonContent.Create(new UpdatePatientRequest(
            "Tran B",
            "female",
            new DateOnly(1990, 5, 15),
            "0901234567",
            "b@email.com",
            "123 ABC",
            "inactive"));

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<PatientEntity>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(patientId, body.Id);
        Assert.Equal("Tran B", body.FullName);
        Assert.Equal("inactive", body.Status);
        await fixture.PatientRepository.Received(1).UpdateAsync(Arg.Is<PatientEntity>(entity =>
            entity.Id == patientId
            && entity.TenantId == tenantId
            && entity.FullName == "Tran B"
            && entity.Status == "inactive"));
    }

    [Fact]
    public async Task UpdatePatientRoute_MissingPatient_ReturnsNotFoundWithoutUpdate()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        fixture.PatientRepository.GetByIdAsync(tenantId, patientId).Returns((PatientEntity?)null);
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Content = JsonContent.Create(new UpdatePatientRequest(
            "Tran B",
            "female",
            new DateOnly(1990, 5, 15),
            "0901234567",
            "b@email.com",
            "123 ABC",
            "active"));

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await fixture.PatientRepository.DidNotReceive().UpdateAsync(Arg.Any<PatientEntity>());
    }

    [Fact]
    public async Task UpdatePatientRoute_TenantHeaderMismatch_ReturnsForbiddenWithoutRepository()
    {
        await using var fixture = await CreateFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{routeTenantId}/patients/{patientId}");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());
        request.Content = JsonContent.Create(new UpdatePatientRequest(
            "Tran B",
            "female",
            new DateOnly(1990, 5, 15),
            "0901234567",
            "b@email.com",
            "123 ABC",
            "active"));

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await fixture.PatientRepository.DidNotReceive().GetByIdAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        await fixture.PatientRepository.DidNotReceive().UpdateAsync(Arg.Any<PatientEntity>());
    }

    [Fact]
    public async Task UpdatePatientInsuranceRoute_ValidTenantHeader_UpdatesInsurance()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        fixture.PatientRepository.GetByIdAsync(tenantId, patientId).Returns(new PatientEntity
        {
            Id = patientId,
            TenantId = tenantId,
            FullName = "Tran B",
            Phone = "0901234567",
            Status = "active"
        });
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/insurance");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Content = JsonContent.Create(new UpdatePatientInsuranceRequest(
            "BHYT",
            "HS-123",
            new DateOnly(2027, 12, 31),
            "Goi tieu chuan",
            "verified",
            "Cap nhat bao hiem theo yeu cau benh nhan"));

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<PatientEntity>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("BHYT", body.InsuranceProvider);
        Assert.Equal("HS-123", body.InsurancePolicyCode);
        await fixture.PatientRepository.Received(1).UpdateInsuranceAsync(Arg.Is<PatientEntity>(entity =>
            entity.Id == patientId
            && entity.TenantId == tenantId
            && entity.InsuranceProvider == "BHYT"
            && entity.InsurancePolicyCode == "HS-123"),
            Arg.Is<PatientSensitiveWriteContext>(context =>
                context.Operation == "insurance.update"
                && context.AuditReason == "Cap nhat bao hiem theo yeu cau benh nhan"));
    }

    [Fact]
    public async Task UpdatePatientInsuranceRoute_MissingAuditReason_ReturnsBadRequestWithoutUpdate()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/insurance");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Content = JsonContent.Create(new UpdatePatientInsuranceRequest(
            "BHYT",
            "HS-123",
            new DateOnly(2027, 12, 31),
            "Goi tieu chuan",
            "verified",
            ""));

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.PatientRepository.DidNotReceive().GetByIdAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        await fixture.PatientRepository.DidNotReceive().UpdateInsuranceAsync(
            Arg.Any<PatientEntity>(),
            Arg.Any<PatientSensitiveWriteContext>());
    }

    [Fact]
    public async Task UpdatePatientEmergencyContactRoute_ValidTenantHeader_UpdatesEmergencyContact()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        fixture.PatientRepository.GetByIdAsync(tenantId, patientId).Returns(new PatientEntity
        {
            Id = patientId,
            TenantId = tenantId,
            FullName = "Tran B",
            Phone = "0901234567",
            Status = "active"
        });
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/emergency-contact");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Content = JsonContent.Create(new UpdatePatientEmergencyContactRequest(
            "Nguyen Minh Anh",
            "Nguoi than",
            "0901000222",
            "Cap nhat lien he khan theo yeu cau benh nhan"));

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<PatientEntity>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("Nguyen Minh Anh", body.EmergencyContactName);
        Assert.Equal("Nguoi than", body.EmergencyContactRelationship);
        Assert.Equal("0901000222", body.EmergencyContactPhone);
        await fixture.PatientRepository.Received(1).UpdateEmergencyContactAsync(Arg.Is<PatientEntity>(entity =>
            entity.Id == patientId
            && entity.TenantId == tenantId
            && entity.EmergencyContactName == "Nguyen Minh Anh"
            && entity.EmergencyContactPhone == "0901000222"),
            Arg.Is<PatientSensitiveWriteContext>(context =>
                context.Operation == "emergency-contact.update"
                && context.AuditReason == "Cap nhat lien he khan theo yeu cau benh nhan"));
    }

    [Fact]
    public async Task UpdatePatientMedicalBackgroundRoute_ValidTenantHeader_UpdatesMedicalBackground()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        fixture.PatientRepository.GetByIdAsync(tenantId, patientId).Returns(new PatientEntity
        {
            Id = patientId,
            TenantId = tenantId,
            FullName = "Tran B",
            Phone = "0901234567",
            Status = "active"
        });
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/medical-background");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Content = JsonContent.Create(new UpdatePatientMedicalBackgroundRequest(
            "Tang huyet ap",
            "Mo ruot thua 2020",
            "Me dai thao duong",
            "Penicillin",
            "Hai san",
            "Phan hoa",
            "Cap nhat tien su va di ung theo yeu cau benh nhan"));

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<PatientEntity>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("Tang huyet ap", body.MedicalHistoryChronic);
        Assert.Equal("Penicillin", body.AllergyDrug);
        await fixture.PatientRepository.Received(1).UpdateMedicalBackgroundAsync(Arg.Is<PatientEntity>(entity =>
            entity.Id == patientId
            && entity.TenantId == tenantId
            && entity.MedicalHistoryChronic == "Tang huyet ap"
            && entity.AllergyDrug == "Penicillin"),
            Arg.Is<PatientSensitiveWriteContext>(context =>
                context.Operation == "medical-background.update"
                && context.FieldKeys.Contains("allergy_drug")
                && context.AuditReason == "Cap nhat tien su va di ung theo yeu cau benh nhan"));
    }

    [Fact]
    public async Task RegisterPatientPortalActionRoute_ValidTenantHeader_PersistsAudit()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        fixture.PatientRepository.GetByIdAsync(tenantId, patientId).Returns(new PatientEntity
        {
            Id = patientId,
            TenantId = tenantId,
            FullName = "Mai Lan",
            Phone = "0901234567",
            Status = "active"
        });
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients/{patientId}/portal-actions");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Correlation-Id", "corr-patient-portal");
        request.Content = JsonContent.Create(new RegisterPatientPortalActionRequest(
            "mark-read",
            "lab-results",
            "lab-cbc-20260510",
            "Cong thuc mau",
            "Danh dau da doc tu patient portal",
            "Benh nhan xem ket qua"));

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<PatientPortalActionAuditResponse>();

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(patientId, body.PatientId);
        Assert.Equal("mark-read", body.ActionType);
        await fixture.PatientRepository.Received(1).InsertPatientPortalActionAuditAsync(Arg.Is<PatientPortalActionAuditEntry>(entry =>
            entry.TenantId == tenantId
            && entry.PatientId == patientId
            && entry.ActionType == "mark-read"
            && entry.Surface == "lab-results"
            && entry.AuditReason == "Benh nhan xem ket qua"
            && entry.CorrelationId == "corr-patient-portal"));
    }

    [Fact]
    public async Task RegisterPatientPortalActionRoute_MissingAuditReason_ReturnsBadRequestWithoutAudit()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients/{patientId}/portal-actions");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Content = JsonContent.Create(new RegisterPatientPortalActionRequest(
            "mark-read",
            "lab-results",
            "lab-cbc-20260510",
            "Cong thuc mau",
            "Danh dau da doc tu patient portal",
            ""));

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.PatientRepository.DidNotReceive().GetByIdAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        await fixture.PatientRepository.DidNotReceive().InsertPatientPortalActionAuditAsync(
            Arg.Any<PatientPortalActionAuditEntry>());
    }

    [Fact]
    public async Task MarkPatientMessageThreadReadRoute_ValidTenantHeader_UpdatesThreadAndPersistsAudit()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var threadId = Guid.NewGuid();
        var updatedThread = new PatientMessageThreadEntry(
            threadId,
            tenantId,
            patientId,
            "BS. Nguyen",
            "Noi tong quat",
            "Hen tai kham",
            DateTime.UtcNow,
            0,
            "[]",
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow);
        fixture.PatientRepository.GetByIdAsync(tenantId, patientId).Returns(new PatientEntity
        {
            Id = patientId,
            TenantId = tenantId,
            FullName = "Mai Lan",
            Phone = "0901234567",
            Status = "active"
        });
        fixture.PatientRepository
            .MarkPatientMessageThreadReadAsync(
                tenantId,
                patientId,
                threadId,
                Arg.Any<PatientPortalActionAuditEntry>())
            .Returns(updatedThread);
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/messages/{threadId}/read");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Correlation-Id", "corr-message-read");
        request.Content = JsonContent.Create(new MarkPatientMessageThreadReadRequest("Benh nhan da doc tin nhan"));

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<PatientMessageThreadResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(threadId, body.Id);
        Assert.Equal(0, body.UnreadCount);
        await fixture.PatientRepository.Received(1).MarkPatientMessageThreadReadAsync(
            tenantId,
            patientId,
            threadId,
            Arg.Is<PatientPortalActionAuditEntry>(entry =>
                entry.TenantId == tenantId
                && entry.PatientId == patientId
                && entry.ActionType == "mark-read"
                && entry.Surface == "messages"
                && entry.TargetId == threadId.ToString("D")
                && entry.AuditReason == "Benh nhan da doc tin nhan"
                && entry.CorrelationId == "corr-message-read"));
    }

    [Fact]
    public async Task MarkPatientMessageThreadReadRoute_MissingAuditReason_ReturnsBadRequestWithoutUpdate()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var threadId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/messages/{threadId}/read");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Content = JsonContent.Create(new MarkPatientMessageThreadReadRequest(""));

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.PatientRepository.DidNotReceive().GetByIdAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        await fixture.PatientRepository.DidNotReceive().MarkPatientMessageThreadReadAsync(
            Arg.Any<Guid>(),
            Arg.Any<Guid>(),
            Arg.Any<Guid>(),
            Arg.Any<PatientPortalActionAuditEntry>());
    }

    private static async Task<CustomerFixture> CreateFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        var patientRepository = Substitute.For<IPatientRepository>();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(patientRepository);
        builder.Services.AddScoped<CustomerHandler>();
        var app = builder.Build();

        app.UseRouting();
        app.UseMiddleware<ClinicSaaS.BuildingBlocks.Tenancy.TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapCustomerEndpoints();

        await app.StartAsync();

        return new CustomerFixture(app, app.GetTestClient(), patientRepository);
    }

    private sealed record PatientListResponse(IReadOnlyList<PatientEntity> Items, int Total);

    private sealed record CustomerFixture(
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
