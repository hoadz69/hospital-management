using System.Net;
using System.Net.Http.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using CatalogService.Api.Endpoints;
using CatalogService.Application;
using CatalogService.Application.Services;
using CatalogService.Application.Staff;
using CatalogService.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

namespace CatalogService.Tests;

/// <summary>
/// Contract test HTTP boundary cho Catalog Service endpoints.
/// </summary>
public sealed class CatalogEndpointTests
{
    [Fact]
    public void MapCatalogEndpoints_RegistersTenantScopedClinicAdminMetadata()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(Substitute.For<IClinicServiceRepository>());
        builder.Services.AddSingleton(Substitute.For<IStaffRepository>());
        builder.Services.AddScoped<CatalogHandler>();
        var app = builder.Build();

        app.MapCatalogEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .ToArray();
        var expectedRoutes = new (string Method, string Route)[]
        {
            ("GET", "/api/tenants/{tenantId:guid}/catalog/services"),
            ("GET", "/api/tenants/{tenantId:guid}/catalog/services/{serviceId:guid}"),
            ("POST", "/api/tenants/{tenantId:guid}/catalog/services"),
            ("PUT", "/api/tenants/{tenantId:guid}/catalog/services/{serviceId:guid}"),
            ("GET", "/api/tenants/{tenantId:guid}/catalog/staff"),
            ("GET", "/api/tenants/{tenantId:guid}/catalog/staff/{staffId:guid}"),
            ("POST", "/api/tenants/{tenantId:guid}/catalog/staff"),
            ("PUT", "/api/tenants/{tenantId:guid}/catalog/staff/{staffId:guid}"),
            ("PUT", "/api/tenants/{tenantId:guid}/catalog/staff/{staffId:guid}/schedule")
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
    public async Task CatalogRoute_MissingTenantHeader_ReturnsBadRequestWithoutRepository()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/tenants/{tenantId}/catalog/services");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.ServiceRepository.DidNotReceive().ListByTenantAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task CatalogRoute_TenantHeaderMismatch_ReturnsForbiddenWithoutRepository()
    {
        await using var fixture = await CreateFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{routeTenantId}/catalog/services");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await fixture.ServiceRepository.DidNotReceive().ListByTenantAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task CatalogRoute_WrongClinicRoleHeader_ReturnsForbiddenWithoutRepository()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/catalog/services");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await fixture.ServiceRepository.DidNotReceive().ListByTenantAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task CatalogRoute_ValidTenantHeader_ReturnsServices()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        fixture.ServiceRepository.ListByTenantAsync(tenantId).Returns(
        [
            new ClinicServiceEntity
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Kham tong quat",
                Status = "active"
            }
        ]);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/catalog/services");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<CatalogListResponse<ClinicServiceEntity>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Single(body.Items);
        await fixture.ServiceRepository.Received(1).ListByTenantAsync(tenantId);
    }

    [Fact]
    public async Task UpdateService_BlankName_ReturnsBadRequest()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        fixture.ServiceRepository.GetByIdAsync(tenantId, serviceId).Returns(new ClinicServiceEntity
        {
            Id = serviceId,
            TenantId = tenantId,
            Name = "Kham cu",
            Category = "general",
            Description = "Mo ta cu",
            DurationMinutes = 30,
            Price = 100000,
            Currency = "VND",
            Status = "active",
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            UpdatedAt = DateTime.UtcNow.AddDays(-2)
        });

        using var response = await fixture.Client.PutAsJsonAsync(
            $"/api/tenants/{tenantId}/catalog/services/{serviceId}",
            new UpdateServiceRequest(" ", "general", "Mo ta", 30, 100000, "VND", "active"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.ServiceRepository.DidNotReceive().UpdateAsync(Arg.Any<ClinicServiceEntity>());
    }

    [Fact]
    public async Task UpdateStaff_BlankName_ReturnsBadRequest()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        fixture.StaffRepository.GetByIdAsync(tenantId, staffId).Returns(new StaffMemberEntity
        {
            Id = staffId,
            TenantId = tenantId,
            FullName = "BS. Cu",
            Role = "doctor",
            Specialization = "Noi tong quat",
            Phone = "0901000000",
            Email = "old@clinic.local",
            Status = "active",
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            UpdatedAt = DateTime.UtcNow.AddDays(-2)
        });

        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/catalog/staff/{staffId}");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Content = JsonContent.Create(new UpdateStaffRequest(
            " ",
            "doctor",
            "Noi tong quat",
            "0901999888",
            "new@clinic.local",
            "active"));

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.StaffRepository.DidNotReceive().UpdateAsync(Arg.Any<StaffMemberEntity>());
    }

    [Fact]
    public async Task UpdateStaffSchedule_InvalidDay_ReturnsBadRequestWithoutRepositoryWrite()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        fixture.StaffRepository.GetByIdAsync(tenantId, staffId).Returns(new StaffMemberEntity
        {
            Id = staffId,
            TenantId = tenantId,
            FullName = "BS. Lan",
            Role = "doctor",
            Status = "active"
        });

        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/catalog/staff/{staffId}/schedule");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Content = JsonContent.Create(new UpdateStaffScheduleRequest(
        [
            new StaffWorkScheduleRequest(8, "08:00", "12:00", true)
        ], []));

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.StaffRepository.DidNotReceive().ReplaceScheduleAsync(
            Arg.Any<Guid>(),
            Arg.Any<Guid>(),
            Arg.Any<IReadOnlyList<StaffWorkScheduleEntity>>(),
            Arg.Any<IReadOnlyList<Guid>>());
    }

    [Fact]
    public async Task UpdateStaffSchedule_MissingSchedule_ReturnsBadRequestWithoutRepositoryWrite()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/catalog/staff/{staffId}/schedule");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Content = JsonContent.Create(new { assignedServices = Array.Empty<Guid>() });

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.StaffRepository.DidNotReceive().ReplaceScheduleAsync(
            Arg.Any<Guid>(),
            Arg.Any<Guid>(),
            Arg.Any<IReadOnlyList<StaffWorkScheduleEntity>>(),
            Arg.Any<IReadOnlyList<Guid>>());
    }

    [Fact]
    public async Task UpdateStaffSchedule_MissingAssignedServices_ReturnsBadRequestWithoutRepositoryWrite()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        fixture.StaffRepository.GetByIdAsync(tenantId, staffId).Returns(new StaffMemberEntity
        {
            Id = staffId,
            TenantId = tenantId,
            FullName = "BS. Lan",
            Role = "doctor",
            Status = "active"
        });
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/catalog/staff/{staffId}/schedule");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Content = JsonContent.Create(new
        {
            schedule = new[]
            {
                new StaffWorkScheduleRequest(1, "08:00", "12:00", true)
            }
        });

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.StaffRepository.DidNotReceive().ReplaceScheduleAsync(
            Arg.Any<Guid>(),
            Arg.Any<Guid>(),
            Arg.Any<IReadOnlyList<StaffWorkScheduleEntity>>(),
            Arg.Any<IReadOnlyList<Guid>>());
    }

    private static async Task<CatalogFixture> CreateFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var serviceRepository = Substitute.For<IClinicServiceRepository>();
        var staffRepository = Substitute.For<IStaffRepository>();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(serviceRepository);
        builder.Services.AddSingleton(staffRepository);
        builder.Services.AddScoped<CatalogHandler>();
        var app = builder.Build();

        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapCatalogEndpoints();

        await app.StartAsync();

        return new CatalogFixture(app, app.GetTestClient(), serviceRepository, staffRepository);
    }

    private sealed record CatalogFixture(
        WebApplication App,
        HttpClient Client,
        IClinicServiceRepository ServiceRepository,
        IStaffRepository StaffRepository) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }

    private sealed record CatalogListResponse<T>(IReadOnlyList<T> Items, int Total);
}
