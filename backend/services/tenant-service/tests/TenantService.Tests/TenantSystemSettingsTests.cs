using System.Net;
using System.Net.Http.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Security;
using ClinicSaaS.Contracts.Tenancy;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TenantService.Api.Endpoints;
using TenantService.Application;
using TenantService.Application.SystemSettings;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit tests, HTTP boundary tests và SQL/Migration shape tests cho Clinic System Settings.
/// </summary>
public sealed class TenantSystemSettingsTests
{
    [Fact]
    public async Task GetAsync_WhenNoRowPersistedYet_ReturnsHydratedDefaultsFromTenantProfile()
    {
        var tenantId = Guid.NewGuid();
        var repo = new FakeTenantSystemSettingsRepository();
        repo.SeedTenant(tenantId, "Phòng khám Đa khoa Aurora", "care@aurora.vn", "028-3812-9999", "12 Nguyễn Huệ, Q1");
        var handler = new TenantSystemSettingsHandler(repo, new FakeUserContextAccessor(UserContext.Anonymous));

        var result = await handler.GetAsync(tenantId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("default-hydrated", result.Value!.Source);
        Assert.Equal("Phòng khám Đa khoa Aurora", result.Value.ClinicInfo.ClinicName);
        Assert.Equal("care@aurora.vn", result.Value.ClinicInfo.ContactEmail);
        Assert.Equal("028-3812-9999", result.Value.ClinicInfo.Hotline);
        Assert.Equal("12 Nguyễn Huệ, Q1", result.Value.ClinicInfo.Address);
        Assert.NotEmpty(result.Value.WorkingHours);
        Assert.NotEmpty(result.Value.HolidayCalendar);
        Assert.NotEmpty(result.Value.Integrations);
        Assert.NotEmpty(result.Value.PaymentProviders);
        Assert.NotEmpty(result.Value.SecurityPolicies);
    }

    [Fact]
    public async Task GetAsync_UnknownTenant_ReturnsNotFoundError()
    {
        var repo = new FakeTenantSystemSettingsRepository();
        var handler = new TenantSystemSettingsHandler(repo, new FakeUserContextAccessor(UserContext.Anonymous));

        var result = await handler.GetAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("tenants.not_found", result.Error.Code);
    }

    [Fact]
    public async Task UpdateAsync_ValidRequest_NormalizesFieldsAndResolvesActorFromContext()
    {
        var tenantId = Guid.NewGuid();
        var repo = new FakeTenantSystemSettingsRepository();
        repo.SeedTenant(tenantId, "Clinic A", "info@clinica.vn", "1900-1111", "10 Lê Lợi");
        var accessor = new FakeUserContextAccessor(new UserContext(
            "clinic-admin-1",
            "admin@clinica.vn",
            new TenantReference(tenantId.ToString(), "clinic-a", "Clinic A"),
            [RoleNames.ClinicAdmin],
            [PermissionCodes.WebsiteCmsWrite],
            IsAuthenticated: true,
            "test-jwt"));
        var handler = new TenantSystemSettingsHandler(repo, accessor);

        var request = CreateValidRequest() with
        {
            ClinicInfo = new ClinicInfoSettingsDto(
                "  Phòng khám Aurora Q1  ",
                " 0314999888 ",
                " GP-999 ",
                " 256 Trần Hưng Đạo ",
                " 1900-6368 ",
                " contact@aurora.vn "),
            AuditReason = "  Cập nhật giờ làm việc cuối tuần  "
        };

        var result = await handler.UpdateAsync(tenantId, request, "fallback-actor", "corr-settings-1", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("admin@clinica.vn", repo.LastActor);
        Assert.Equal("corr-settings-1", repo.LastCorrelationId);
        Assert.Equal("Phòng khám Aurora Q1", result.Value!.ClinicInfo.ClinicName);
        Assert.Equal("0314999888", result.Value.ClinicInfo.TaxCode);
        Assert.Equal("Cập nhật giờ làm việc cuối tuần", result.Value.AuditReason);
        Assert.Equal("postgresql-live", result.Value.Source);
    }

    [Theory]
    [InlineData("Using sk_live_abc123456789")]
    [InlineData("Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxIn0.sig")]
    [InlineData("-----BEGIN PRIVATE KEY-----")]
    [InlineData("Password=mySecretPassword123")]
    [InlineData("api_key=1234567890abcdef")]
    [InlineData("ghp_abcdefghijklmnopqrstuvwxyz1234")]
    public async Task UpdateAsync_SecretInAnyField_RejectsWithValidationError(string secretValue)
    {
        var tenantId = Guid.NewGuid();
        var repo = new FakeTenantSystemSettingsRepository();
        repo.SeedTenant(tenantId, "Clinic A", "info@clinica.vn", "1900-1111", "10 Lê Lợi");
        var handler = new TenantSystemSettingsHandler(repo, new FakeUserContextAccessor(UserContext.Anonymous));

        var request = CreateValidRequest() with
        {
            Integrations =
            [
                new IntegrationToggleDto("zalo-oa", "Zalo OA", "Zalo OA", secretValue, true)
            ]
        };

        var result = await handler.UpdateAsync(tenantId, request, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("system_settings.validation", result.Error.Code);
        Assert.Contains("integrations[0].helper", result.Error.Details!.Keys);
        Assert.Null(repo.LastActor);
    }

    [Fact]
    public async Task UpdateAsync_InvalidEmailOrMissingAuditReason_ReturnsValidationError()
    {
        var tenantId = Guid.NewGuid();
        var repo = new FakeTenantSystemSettingsRepository();
        repo.SeedTenant(tenantId, "Clinic A", "info@clinica.vn", "1900-1111", "10 Lê Lợi");
        var handler = new TenantSystemSettingsHandler(repo, new FakeUserContextAccessor(UserContext.Anonymous));

        var request = CreateValidRequest() with
        {
            ClinicInfo = CreateValidRequest().ClinicInfo with { ContactEmail = "not-an-email" },
            AuditReason = "   "
        };

        var result = await handler.UpdateAsync(tenantId, request, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("system_settings.validation", result.Error.Code);
        Assert.Contains("clinicInfo.contactEmail", result.Error.Details!.Keys);
        Assert.Contains("auditReason", result.Error.Details.Keys);
    }

    [Fact]
    public async Task SystemSettingsEndpoints_GuardTenantScopeAndClinicRole()
    {
        var tenantId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();
        await using var fixture = await CreateApiFixtureAsync(tenantId);

        using var missingHeader = await fixture.Client.GetAsync($"/api/tenants/{tenantId}/system-settings");
        Assert.Equal(HttpStatusCode.BadRequest, missingHeader.StatusCode);

        using var mismatchRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/system-settings");
        mismatchRequest.Headers.Add("X-Tenant-Id", otherTenantId.ToString());
        mismatchRequest.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        using var mismatchResponse = await fixture.Client.SendAsync(mismatchRequest);
        Assert.Equal(HttpStatusCode.Forbidden, mismatchResponse.StatusCode);

        using var wrongRoleRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/system-settings")
        {
            Content = JsonContent.Create(CreateValidRequest())
        };
        wrongRoleRequest.Headers.Add("X-Tenant-Id", tenantId.ToString());
        wrongRoleRequest.Headers.Add("X-Clinic-Role", RoleNames.OwnerSuperAdmin);
        using var wrongRoleResponse = await fixture.Client.SendAsync(wrongRoleRequest);
        Assert.Equal(HttpStatusCode.Forbidden, wrongRoleResponse.StatusCode);
    }

    [Fact]
    public async Task SystemSettingsEndpoints_GetAndPut_RoundTripsPersistedSettings()
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateApiFixtureAsync(tenantId);

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/system-settings");
        getRequest.Headers.Add("X-Tenant-Id", tenantId.ToString());
        getRequest.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        using var getResponse = await fixture.Client.SendAsync(getRequest);
        var initial = await getResponse.Content.ReadFromJsonAsync<TenantSystemSettingsResponse>();

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.NotNull(initial);
        Assert.Equal("default-hydrated", initial!.Source);

        var updatedPayload = CreateValidRequest() with
        {
            AnalyticsTracker = new AnalyticsTrackerSettingsDto("G-NEW999", "123456789", true, true, true),
            AuditReason = "Bật tracking GA4 mới."
        };
        using var putRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/system-settings")
        {
            Content = JsonContent.Create(updatedPayload)
        };
        putRequest.Headers.Add("X-Tenant-Id", tenantId.ToString());
        putRequest.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        using var putResponse = await fixture.Client.SendAsync(putRequest);
        var saved = await putResponse.Content.ReadFromJsonAsync<TenantSystemSettingsResponse>();

        Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);
        Assert.NotNull(saved);
        Assert.Equal("postgresql-live", saved!.Source);
        Assert.Equal("G-NEW999", saved.AnalyticsTracker.GaMeasurementId);
        Assert.Equal("Bật tracking GA4 mới.", saved.AuditReason);
    }

    [Fact]
    public void Migration0008_And_Repository_ContainIdempotentSchemaSeedAndAuditTransaction()
    {
        var migrationSql = File.ReadAllText(FindRepoFile(
            "backend", "services", "tenant-service", "src", "TenantService.Infrastructure", "Migrations",
            "0008_create_tenant_system_settings.sql"));
        var repoSource = File.ReadAllText(FindRepoFile(
            "backend", "services", "tenant-service", "src", "TenantService.Infrastructure", "Persistence",
            "DapperTenantSystemSettingsRepository.cs"));

        Assert.Contains("CREATE TABLE IF NOT EXISTS platform.tenant_system_settings", migrationSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("REFERENCES platform.tenants (id) ON DELETE CASCADE", migrationSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("b73f1d08-c105-4171-8e56-9b133c437de6", migrationSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ON CONFLICT (tenant_id) DO NOTHING", migrationSql, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("BeginTransactionAsync", repoSource, StringComparison.Ordinal);
        Assert.Contains("ON CONFLICT (tenant_id) DO UPDATE", repoSource, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DapperOwnerAuditLogRepository.InsertAuditLogAsync", repoSource, StringComparison.Ordinal);
        Assert.Contains("DbType.DateTimeOffset", repoSource, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"\bDbType\.DateTime\b", repoSource);
    }

    private static UpsertTenantSystemSettingsRequest CreateValidRequest()
    {
        return new UpsertTenantSystemSettingsRequest(
            TenantSystemSettingsDefaults.CreateClinicInfo("Phòng khám Aurora", "contact@aurora.vn", "1900-6368", "256 Trần Hưng Đạo"),
            TenantSystemSettingsDefaults.CreateWorkingHours(),
            TenantSystemSettingsDefaults.CreateHolidayCalendar(),
            TenantSystemSettingsDefaults.CreateIntegrations(),
            TenantSystemSettingsDefaults.CreatePaymentProviders(),
            TenantSystemSettingsDefaults.CreateAnalyticsTracker(),
            TenantSystemSettingsDefaults.CreateSecurityPolicies(),
            AuditReason: "Cập nhật cấu hình phòng khám.",
            UpdatedBy: null);
    }

    private static async Task<ApiFixture> CreateApiFixtureAsync(Guid seededTenantId)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Staging" });
        builder.WebHost.UseTestServer();
        var repo = new FakeTenantSystemSettingsRepository();
        repo.SeedTenant(seededTenantId, "Phòng khám Aurora", "contact@aurora.vn", "1900-6368", "256 Trần Hưng Đạo");
        builder.Services.AddTenantServiceApplication();
        builder.Services.AddSingleton<ITenantSystemSettingsRepository>(repo);
        var app = builder.Build();

        app.UseRouting();
        app.UseMiddleware<TenantService.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<TenantService.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapTenantSystemSettingsEndpoints();

        await app.StartAsync();
        return new ApiFixture(app, app.GetTestClient(), repo);
    }

    private static string FindRepoFile(params string[] segments)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(new[] { directory.FullName }.Concat(segments).ToArray());
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"File '{Path.Combine(segments)}' was not found.");
    }

    private sealed class FakeTenantSystemSettingsRepository : ITenantSystemSettingsRepository
    {
        private readonly Dictionary<Guid, (string Name, string Email, string Phone, string Address)> _tenants = [];
        private readonly Dictionary<Guid, TenantSystemSettingsResponse> _settings = [];

        public string? LastActor { get; private set; }
        public string? LastCorrelationId { get; private set; }

        public void SeedTenant(Guid tenantId, string name, string email, string phone, string address)
        {
            _tenants[tenantId] = (name, email, phone, address);
        }

        public Task<TenantSystemSettingsResponse?> GetAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            if (!_tenants.TryGetValue(tenantId, out var tenant))
            {
                return Task.FromResult<TenantSystemSettingsResponse?>(null);
            }

            if (_settings.TryGetValue(tenantId, out var existing))
            {
                return Task.FromResult<TenantSystemSettingsResponse?>(existing);
            }

            return Task.FromResult<TenantSystemSettingsResponse?>(new TenantSystemSettingsResponse(
                tenantId,
                TenantSystemSettingsDefaults.CreateClinicInfo(tenant.Name, tenant.Email, tenant.Phone, tenant.Address),
                TenantSystemSettingsDefaults.CreateWorkingHours(),
                TenantSystemSettingsDefaults.CreateHolidayCalendar(),
                TenantSystemSettingsDefaults.CreateIntegrations(),
                TenantSystemSettingsDefaults.CreatePaymentProviders(),
                TenantSystemSettingsDefaults.CreateAnalyticsTracker(),
                TenantSystemSettingsDefaults.CreateSecurityPolicies(),
                null,
                null,
                DateTimeOffset.UtcNow,
                "default-hydrated"));
        }

        public Task<TenantSystemSettingsResponse?> UpsertAsync(
            Guid tenantId,
            UpsertTenantSystemSettingsRequest request,
            string actor,
            string? correlationId,
            DateTimeOffset now,
            CancellationToken cancellationToken)
        {
            if (!_tenants.ContainsKey(tenantId))
            {
                return Task.FromResult<TenantSystemSettingsResponse?>(null);
            }

            LastActor = actor;
            LastCorrelationId = correlationId;

            var saved = new TenantSystemSettingsResponse(
                tenantId,
                request.ClinicInfo,
                request.WorkingHours,
                request.HolidayCalendar,
                request.Integrations,
                request.PaymentProviders,
                request.AnalyticsTracker,
                request.SecurityPolicies,
                request.AuditReason,
                actor,
                now,
                "postgresql-live");
            _settings[tenantId] = saved;
            return Task.FromResult<TenantSystemSettingsResponse?>(saved);
        }
    }

    private sealed class FakeUserContextAccessor(UserContext current) : IUserContextAccessor
    {
        public UserContext Current { get; private set; } = current;

        public void SetCurrent(UserContext userContext) => Current = userContext;
    }

    private sealed record ApiFixture(
        WebApplication App,
        HttpClient Client,
        FakeTenantSystemSettingsRepository Repository) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
