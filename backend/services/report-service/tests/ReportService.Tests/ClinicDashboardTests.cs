using System.Net;
using System.Net.Http.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Reports;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ReportService.Api.Endpoints;
using ReportService.Application;
using ReportService.Application.Reports;
using Xunit;

namespace ReportService.Tests;

/// <summary>
/// Unit tests, API boundary tests và SQL shape tests cho Clinic Dashboard Overview.
/// </summary>
public sealed class ClinicDashboardTests
{
    [Fact]
    public async Task GetOverviewAsync_ValidTenant_ReturnsSeededDashboardSnapshot()
    {
        var tenantId = Guid.NewGuid();
        var fixedNow = new DateTimeOffset(2026, 12, 6, 9, 30, 0, TimeSpan.Zero);
        var timeProvider = new FixedTimeProvider(fixedNow);
        var repository = new InMemoryClinicDashboardRepository(timeProvider);
        var expectedDate = DateOnly.FromDateTime(fixedNow.UtcDateTime);

        repository.Seed(new DashboardOverviewResponse(
            tenantId,
            expectedDate,
            new DashboardKpiSummaryDto(12, 4, 15_500_000, 4.2, 6, 5, 7),
            [
                new DashboardTimelineSlotDto(
                    Guid.NewGuid(),
                    "08:30",
                    "09:00",
                    "Nguyễn Văn A",
                    "BS. Trần Minh",
                    "Khám tổng quát",
                    "confirmed",
                    "confirmed",
                    "BS. Trần Minh · Khám tổng quát · Nguyễn Văn A (confirmed)")
            ],
            [
                new DashboardRecentPatientDto(
                    Guid.NewGuid(),
                    "Lê Thị B",
                    "0909123456",
                    "06/12/2026",
                    fixedNow.AddHours(-2))
            ],
            "postgresql-live",
            fixedNow));

        var tenantAccessor = new TenantContextAccessor();
        tenantAccessor.SetCurrent(new TenantContext(tenantId.ToString(), "X-Tenant-Id"));
        var handler = new ClinicDashboardHandler(repository, tenantAccessor, timeProvider);

        var result = await handler.GetOverviewAsync(tenantId, date: null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal(expectedDate, result.Value.Date);
        Assert.Equal(12, result.Value.Kpis.TodayAppointments);
        Assert.Equal(4, result.Value.Kpis.PendingAppointments);
        Assert.Equal(15_500_000, result.Value.Kpis.RevenueTodayVnd);
        Assert.Equal(5, result.Value.Kpis.ActiveDoctors);
        Assert.Equal(7, result.Value.Kpis.TotalDoctors);
        Assert.Single(result.Value.TimelineSlots);
        Assert.Single(result.Value.RecentPatients);
        Assert.Equal("postgresql-live", result.Value.Source);
    }

    [Fact]
    public async Task GetOverviewAsync_EmptyTenantId_ReturnsValidationError()
    {
        var repository = new InMemoryClinicDashboardRepository();
        var tenantAccessor = new TenantContextAccessor();
        var handler = new ClinicDashboardHandler(repository, tenantAccessor);

        var result = await handler.GetOverviewAsync(Guid.Empty, date: null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("reports.validation", result.Error.Code);
        Assert.Contains("tenantId", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task GetOverviewAsync_TenantMismatch_ReturnsTenantMismatchError()
    {
        var routeTenantId = Guid.NewGuid();
        var contextTenantId = Guid.NewGuid();
        var repository = new InMemoryClinicDashboardRepository();
        var tenantAccessor = new TenantContextAccessor();
        tenantAccessor.SetCurrent(new TenantContext(contextTenantId.ToString(), "X-Tenant-Id"));
        var handler = new ClinicDashboardHandler(repository, tenantAccessor);

        var result = await handler.GetOverviewAsync(routeTenantId, date: null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("reports.tenant_mismatch", result.Error.Code);
    }

    [Fact]
    public async Task DashboardOverviewEndpoint_MissingTenantHeader_ReturnsBadRequest()
    {
        await using var fixture = await CreateApiFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/tenants/{tenantId}/dashboard/overview");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DashboardOverviewEndpoint_TenantMismatch_ReturnsForbidden()
    {
        await using var fixture = await CreateApiFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{routeTenantId}/dashboard/overview");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DashboardOverviewEndpoint_WrongClinicRole_ReturnsForbidden()
    {
        await using var fixture = await CreateApiFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/dashboard/overview");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DashboardOverviewEndpoint_ValidClinicAdminRequest_ReturnsOverviewPayload()
    {
        await using var fixture = await CreateApiFixtureAsync();
        var tenantId = Guid.NewGuid();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        fixture.Repository.Seed(new DashboardOverviewResponse(
            tenantId,
            today,
            new DashboardKpiSummaryDto(8, 3, 6_200_000, 2.5, 4, 3, 4),
            [
                new DashboardTimelineSlotDto(
                    Guid.NewGuid(),
                    "09:00",
                    "09:30",
                    "Phạm Văn C",
                    "BS. Lan",
                    "Tư vấn dinh dưỡng",
                    "waiting",
                    "pending",
                    "BS. Lan · Tư vấn dinh dưỡng · Phạm Văn C (waiting)")
            ],
            [
                new DashboardRecentPatientDto(
                    Guid.NewGuid(),
                    "Ngô Thị D",
                    "0911222333",
                    today.ToString("dd/MM/yyyy"),
                    DateTimeOffset.UtcNow)
            ],
            "postgresql-live",
            DateTimeOffset.UtcNow));

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/dashboard/overview");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<DashboardOverviewResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body!.TenantId);
        Assert.Equal(8, body.Kpis.TodayAppointments);
        Assert.Equal(3, body.Kpis.PendingAppointments);
        Assert.Equal(6_200_000, body.Kpis.RevenueTodayVnd);
        Assert.Equal("postgresql-live", body.Source);
        Assert.Single(body.TimelineSlots);
        Assert.Single(body.RecentPatients);
    }

    [Fact]
    public void ProgramAndRepositorySource_EnforceMiddlewareAndSpecSqlPredicates()
    {
        var programSource = File.ReadAllText(FindRepoFile(
            "backend", "services", "report-service", "src", "ReportService.Api", "Program.cs"));
        var repoSource = File.ReadAllText(FindRepoFile(
            "backend", "services", "report-service", "src", "ReportService.Infrastructure", "Persistence", "DapperClinicDashboardRepository.cs"));

        var routingIndex = programSource.IndexOf("app.UseRouting();", StringComparison.Ordinal);
        var tenantIndex = programSource.IndexOf("app.UseMiddleware<TenantContextMiddleware>();", StringComparison.Ordinal);
        var authIndex = programSource.IndexOf("app.UseMiddleware<AuthRbacPlaceholderMiddleware>();", StringComparison.Ordinal);

        Assert.True(routingIndex >= 0);
        Assert.True(tenantIndex > routingIndex);
        Assert.True(authIndex > tenantIndex);
        Assert.Contains("app.MapClinicDashboardEndpoints();", programSource, StringComparison.Ordinal);

        Assert.Contains("status IN ('confirmed', 'waiting')", repoSource, StringComparison.Ordinal);
        Assert.Contains("status = 'no_show'", repoSource, StringComparison.Ordinal);
        Assert.Contains("role = 'doctor'", repoSource, StringComparison.Ordinal);
        Assert.Contains("booking.appointments", repoSource, StringComparison.Ordinal);
        Assert.Contains("customer.patients", repoSource, StringComparison.Ordinal);
        Assert.Contains("catalog.staff_members", repoSource, StringComparison.Ordinal);
        Assert.Contains("billing.clinic_patient_payments", repoSource, StringComparison.Ordinal);
        Assert.Contains("PostgresErrorCodes.UndefinedTable", repoSource, StringComparison.Ordinal);
        Assert.Contains("\"postgresql-live\"", repoSource, StringComparison.Ordinal);
    }

    [Fact]
    public void DapperClinicDashboardRepository_NeverPassesRawDateOnlyOrTimeOnlyToDapperParameters()
    {
        var repoSource = File.ReadAllText(FindRepoFile(
            "backend", "services", "report-service", "src", "ReportService.Infrastructure", "Persistence", "DapperClinicDashboardRepository.cs"));

        Assert.Contains("date.ToDateTime(TimeOnly.MinValue)", repoSource, StringComparison.Ordinal);
        Assert.Contains("DbType.Date", repoSource, StringComparison.Ordinal);
        Assert.Contains("@Date::date", repoSource, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"new\s*\{[^}]*\bDate\s*=\s*date\b", repoSource);
        Assert.DoesNotMatch(@"parameters\.Add\([^)]*,\s*date\s*(?:,|\))", repoSource);
        Assert.DoesNotMatch(@"Query(?:AppointmentMetrics|TimelineSlots)Async\([^)]*\bDateOnly\b", repoSource);
        Assert.DoesNotMatch(@"new\s*\{[^}]*\b(DateOnly|TimeOnly)\b", repoSource);
    }

    private static async Task<ApiFixture> CreateApiFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        var repository = new InMemoryClinicDashboardRepository();
        builder.Services.AddReportServiceApplication();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton<IClinicDashboardRepository>(repository);
        builder.Services.AddSingleton<IReportExportRepository, ThrowingExportRepository>();
        var app = builder.Build();

        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapReportExportEndpoints();
        app.MapClinicDashboardEndpoints();

        await app.StartAsync();
        return new ApiFixture(app, app.GetTestClient(), repository);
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

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class ThrowingExportRepository : IReportExportRepository
    {
        public Task<ReportExportResponse> RegisterExportRequestAsync(ReportExportResponse request, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<ReportExportQueryResult> ListExportRequestsAsync(Guid tenantId, int limit, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<ReportExportResponse?> GetExportRequestAsync(Guid tenantId, Guid exportRequestId, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }

    private sealed record ApiFixture(
        WebApplication App,
        HttpClient Client,
        InMemoryClinicDashboardRepository Repository) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
