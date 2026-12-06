using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TenantService.Api.Endpoints;
using TenantService.Application.Tenants;
using TenantService.Domain.Tenants;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Kiểm tra anonymous `GET /api/public/tenants/{tenantId}/status` và chặn `RoleNames.Patient` trên TenantService.
/// </summary>
public sealed class PublicTenantStatusEndpointTests
{
    [Fact]
    public async Task PublicTenantStatus_ActiveTenant_ReturnsAnonymousOkWithIsSuspendedFalse()
    {
        var tenantId = Guid.NewGuid();
        var repo = new InMemoryTenantRepo();
        repo.Seed(CreateTenant(tenantId, "aurora-dental", "Nha khoa Aurora", TenantStatus.Active));
        await using var fixture = await CreateFixtureAsync(repo);

        using var response = await fixture.Client.GetAsync($"/api/public/tenants/{tenantId}/status");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(tenantId, doc.RootElement.GetProperty("tenantId").GetGuid());
        Assert.Equal("aurora-dental", doc.RootElement.GetProperty("slug").GetString());
        Assert.Equal("Nha khoa Aurora", doc.RootElement.GetProperty("name").GetString());
        Assert.Equal("Active", doc.RootElement.GetProperty("status").GetString());
        Assert.False(doc.RootElement.GetProperty("isSuspended").GetBoolean());
    }

    [Theory]
    [InlineData(TenantStatus.Suspended, "Suspended")]
    [InlineData(TenantStatus.Archived, "Archived")]
    public async Task PublicTenantStatus_SuspendedOrArchivedTenant_ReturnsIsSuspendedTrue(
        TenantStatus status,
        string expectedStatus)
    {
        var tenantId = Guid.NewGuid();
        var repo = new InMemoryTenantRepo();
        repo.Seed(CreateTenant(tenantId, "locked-clinic", "Locked Clinic", status));
        await using var fixture = await CreateFixtureAsync(repo);

        using var response = await fixture.Client.GetAsync($"/api/public/tenants/{tenantId}/status");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(expectedStatus, doc.RootElement.GetProperty("status").GetString());
        Assert.True(doc.RootElement.GetProperty("isSuspended").GetBoolean());
    }

    [Fact]
    public async Task PublicTenantStatus_MissingTenant_ReturnsNotFound()
    {
        await using var fixture = await CreateFixtureAsync(new InMemoryTenantRepo());

        using var response = await fixture.Client.GetAsync($"/api/public/tenants/{Guid.NewGuid()}/status");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task OwnerTenantRoutes_PatientRole_ReturnsForbidden()
    {
        var tenantId = Guid.NewGuid();
        var repo = new InMemoryTenantRepo();
        repo.Seed(CreateTenant(tenantId, "aurora", "Aurora", TenantStatus.Active));
        await using var fixture = await CreateFixtureAsync(repo);

        var patientJwt = CreateJwt(tenantId, RoleNames.Patient);
        using var listReq = new HttpRequestMessage(HttpMethod.Get, "/api/tenants/");
        listReq.Headers.Add("Authorization", $"Bearer {patientJwt}");
        using var listRes = await fixture.Client.SendAsync(listReq);
        Assert.Equal(HttpStatusCode.Forbidden, listRes.StatusCode);

        using var getReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}");
        getReq.Headers.Add("Authorization", $"Bearer {patientJwt}");
        using var getRes = await fixture.Client.SendAsync(getReq);
        Assert.Equal(HttpStatusCode.Forbidden, getRes.StatusCode);
    }

    private static Tenant CreateTenant(Guid id, string slug, string name, TenantStatus status)
    {
        var now = DateTimeOffset.UtcNow;
        return new Tenant(
            id,
            slug,
            name,
            status,
            new PlanReference("growth", "Growth"),
            new ClinicProfile(id, name, "care@clinic.vn", "0901234567", "123 Le Loi", "Dental"),
            [],
            [],
            now,
            now,
            status == TenantStatus.Active ? now : null,
            status == TenantStatus.Suspended ? now : null,
            status == TenantStatus.Archived ? now : null);
    }

    private static string CreateJwt(Guid tenantId, string role)
    {
        var header = EncodeBase64Url("{\"alg\":\"none\",\"typ\":\"JWT\"}");
        var payload = EncodeBase64Url(JsonSerializer.Serialize(new
        {
            sub = Guid.NewGuid().ToString("D"),
            tenant_id = tenantId.ToString("D"),
            patient_id = Guid.NewGuid().ToString("D"),
            role
        }));
        return $"{header}.{payload}.sig";
    }

    private static string EncodeBase64Url(string value)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static async Task<Fixture> CreateFixtureAsync(InMemoryTenantRepo repo)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Staging" });
        builder.WebHost.UseTestServer();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton<ITenantRepository>(repo);
        builder.Services.AddScoped<CreateTenantHandler>();
        builder.Services.AddScoped<ListTenantsHandler>();
        builder.Services.AddScoped<GetTenantByIdHandler>();
        builder.Services.AddScoped<UpdateTenantStatusHandler>();

        var app = builder.Build();
        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapTenantEndpoints();
        await app.StartAsync();

        return new Fixture(app, app.GetTestClient());
    }

    private sealed record Fixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }

    private sealed class InMemoryTenantRepo : ITenantRepository
    {
        private readonly Dictionary<Guid, Tenant> _tenants = [];

        public void Seed(Tenant tenant) => _tenants[tenant.Id] = tenant;

        public Task<Tenant?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult(_tenants.GetValueOrDefault(tenantId));

        public Task<Result<Tenant>> CreateAsync(Tenant tenant, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<TenantListPage> ListAsync(TenantListQuery query, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<Result<Tenant>> UpdateStatusAsync(Guid tenantId, TenantStatus status, DateTimeOffset now, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }
}
