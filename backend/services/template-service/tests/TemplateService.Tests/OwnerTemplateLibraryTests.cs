using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Templates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TemplateService.Api.Endpoints;
using TemplateService.Application;
using TemplateService.Application.Templates;
using Xunit;

namespace TemplateService.Tests;

/// <summary>
/// Unit tests và TestServer HTTP tests cho Global Template Library V3 của Owner Admin.
/// </summary>
public sealed class OwnerTemplateLibraryTests
{
    private static readonly HashSet<string> AllowedTenantModuleCodes =
    [
        "website",
        "booking",
        "catalog",
        "payments",
        "reports",
        "notifications"
    ];

    /// <summary>
    /// Xác nhận danh mục V3 trả đủ 6 template chuẩn với mã module hợp lệ của TenantModuleCode.
    /// </summary>
    [Fact]
    public async Task ListTemplatesAsync_ReturnsAllSixV3TemplatesWithValidModuleCodes()
    {
        var handler = new OwnerTemplateLibraryHandler(new FakeCountRepository(new Dictionary<string, int>()));

        var response = await handler.ListTemplatesAsync(search: null, specialty: null, CancellationToken.None);

        Assert.Equal(6, response.TotalTemplates);
        Assert.Equal(6, response.Items.Count);
        Assert.Equal(0, response.TotalActiveTenants);
        Assert.Equal("template-service-db", response.Source);
        Assert.Equal(
            [
                "dental-smile-v3",
                "optic-care-v3",
                "happy-kids-v3",
                "medicore-general-v3",
                "derma-glow-v3",
                "custom-canvas-v3"
            ],
            response.Items.Select(item => item.TemplateKey).ToArray());

        foreach (var item in response.Items)
        {
            Assert.NotEmpty(item.DefaultModules);
            Assert.All(item.DefaultModules, moduleCode => Assert.Contains(moduleCode, AllowedTenantModuleCodes));
            Assert.Equal(["full", "style-only", "content-only"], item.SupportedModes);
            Assert.NotEmpty(item.Sections);
            Assert.StartsWith("#", item.PrimaryColor, StringComparison.Ordinal);
            Assert.StartsWith("#", item.AccentColor, StringComparison.Ordinal);
            Assert.StartsWith("#", item.SurfaceTint, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Xác nhận số lượng tenant từ DB được cộng gộp cả alias legacy ("dental", "general") lẫn key V3.
    /// </summary>
    [Fact]
    public async Task ListTemplatesAsync_MapsLegacyAndV3ActiveCountsCorrectly()
    {
        var repository = new FakeCountRepository(new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["dental"] = 4,
            ["dental-smile-v3"] = 2,
            ["general"] = 5,
            ["optic-care-v3"] = 3
        });
        var handler = new OwnerTemplateLibraryHandler(repository);

        var response = await handler.ListTemplatesAsync(search: null, specialty: null, CancellationToken.None);

        var countsByKey = response.Items.ToDictionary(item => item.TemplateKey, item => item.ActiveTenantCount);
        Assert.Equal(6, countsByKey["dental-smile-v3"]);
        Assert.Equal(5, countsByKey["medicore-general-v3"]);
        Assert.Equal(3, countsByKey["optic-care-v3"]);
        Assert.Equal(0, countsByKey["happy-kids-v3"]);
        Assert.Equal(0, countsByKey["derma-glow-v3"]);
        Assert.Equal(0, countsByKey["custom-canvas-v3"]);
        Assert.Equal(14, response.TotalActiveTenants);
    }

    /// <summary>
    /// Xác nhận bộ lọc search tìm không phân biệt hoa thường trên key, tên, chuyên khoa và tagline nhưng giữ nguyên tổng platform.
    /// </summary>
    [Fact]
    public async Task ListTemplatesAsync_SearchFilter_MatchesExpectedTemplatesAndPreservesTotals()
    {
        var repository = new FakeCountRepository(new Dictionary<string, int>
        {
            ["dental"] = 7,
            ["optic-care-v3"] = 2
        });
        var handler = new OwnerTemplateLibraryHandler(repository);

        var response = await handler.ListTemplatesAsync(search: "LASIK", specialty: null, CancellationToken.None);

        var item = Assert.Single(response.Items);
        Assert.Equal("optic-care-v3", item.TemplateKey);
        Assert.Equal(6, response.TotalTemplates);
        Assert.Equal(9, response.TotalActiveTenants);
    }

    /// <summary>
    /// Xác nhận bộ lọc specialty khớp chính xác không phân biệt hoa thường và coi "all" như không lọc.
    /// </summary>
    [Fact]
    public async Task ListTemplatesAsync_SpecialtyFilter_FiltersExactAndSupportsAll()
    {
        var handler = new OwnerTemplateLibraryHandler(new FakeCountRepository(new Dictionary<string, int>()));

        var filtered = await handler.ListTemplatesAsync(
            search: null,
            specialty: "răng hàm mặt & thẩm mỹ",
            CancellationToken.None);

        var single = Assert.Single(filtered.Items);
        Assert.Equal("dental-smile-v3", single.TemplateKey);

        var all = await handler.ListTemplatesAsync(search: null, specialty: "all", CancellationToken.None);
        Assert.Equal(6, all.Items.Count);
    }

    /// <summary>
    /// Xác nhận DI Application đăng ký OwnerTemplateLibraryHandler đầy đủ.
    /// </summary>
    [Fact]
    public void AddTemplateServiceApplication_RegistersOwnerTemplateLibraryHandler()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ITenantTemplateStateRepository>(new FakeCountRepository(new Dictionary<string, int>()));
        services.AddTemplateServiceApplication();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetService<OwnerTemplateLibraryHandler>();
        Assert.NotNull(handler);
    }

    /// <summary>
    /// Xác nhận HTTP boundary GET /api/owner/templates chặn spoofing qua Bearer clinic.admin hoặc X-Clinic-Role và cho phép owner.super_admin hợp lệ.
    /// </summary>
    [Fact]
    public async Task OwnerTemplatesEndpoint_EnforcesAntiSpoofingRbacAndAllowsOwnerSuperAdmin()
    {
        await using var fixture = await CreateTemplateApiFixtureAsync(new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["dental"] = 4,
            ["optic-care-v3"] = 2
        });

        using var spoofedBearerRequest = new HttpRequestMessage(HttpMethod.Get, "/api/owner/templates");
        spoofedBearerRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateUnsignedJwt(RoleNames.ClinicAdmin));
        spoofedBearerRequest.Headers.Add("X-Owner-Role", "OwnerSuperAdmin");
        using var spoofedBearerResponse = await fixture.Client.SendAsync(spoofedBearerRequest);
        Assert.Equal(HttpStatusCode.Forbidden, spoofedBearerResponse.StatusCode);

        using var spoofedClinicHeaderRequest = new HttpRequestMessage(HttpMethod.Get, "/api/owner/templates");
        spoofedClinicHeaderRequest.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        spoofedClinicHeaderRequest.Headers.Add("X-Owner-Role", "OwnerSuperAdmin");
        using var spoofedClinicHeaderResponse = await fixture.Client.SendAsync(spoofedClinicHeaderRequest);
        Assert.Equal(HttpStatusCode.Forbidden, spoofedClinicHeaderResponse.StatusCode);

        using var validHeaderRequest = new HttpRequestMessage(HttpMethod.Get, "/api/owner/templates");
        validHeaderRequest.Headers.Add("X-Owner-Role", $" {RoleNames.OwnerSuperAdmin} ");
        using var validHeaderResponse = await fixture.Client.SendAsync(validHeaderRequest);
        Assert.Equal(HttpStatusCode.OK, validHeaderResponse.StatusCode);

        var body = await validHeaderResponse.Content.ReadFromJsonAsync<OwnerTemplateListResponse>();
        Assert.NotNull(body);
        Assert.Equal(6, body.TotalTemplates);
        Assert.Equal(6, body.TotalActiveTenants);
        Assert.Equal("template-service-db", body.Source);

        using var validBearerRequest = new HttpRequestMessage(HttpMethod.Get, "/api/owner/templates?search=nha");
        validBearerRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateUnsignedJwt(RoleNames.OwnerSuperAdmin));
        using var validBearerResponse = await fixture.Client.SendAsync(validBearerRequest);
        Assert.Equal(HttpStatusCode.OK, validBearerResponse.StatusCode);

        var filteredBody = await validBearerResponse.Content.ReadFromJsonAsync<OwnerTemplateListResponse>();
        Assert.NotNull(filteredBody);
        Assert.Contains(filteredBody.Items, item => item.TemplateKey == "dental-smile-v3" && item.ActiveTenantCount == 4);
    }

    /// <summary>
    /// Xác nhận Dapper repository và TemplateEndpoints tuân thủ SQL group-by và anti-spoofing RBAC.
    /// </summary>
    [Fact]
    public void RepositoryAndEndpoints_ContainExpectedSqlAndAntiSpoofingChecks()
    {
        var root = FindRepositoryRoot();
        var repoSource = File.ReadAllText(Path.Combine(
            root,
            "backend",
            "services",
            "template-service",
            "src",
            "TemplateService.Infrastructure",
            "Persistence",
            "DapperTenantTemplateStateRepository.cs"));

        Assert.Contains("GetActiveTemplateCountsByKeyAsync", repoSource, StringComparison.Ordinal);
        Assert.Contains("from template.active_tenant_templates", repoSource, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("group by template_key", repoSource, StringComparison.OrdinalIgnoreCase);

        var endpointsSource = File.ReadAllText(Path.Combine(
            root,
            "backend",
            "services",
            "template-service",
            "src",
            "TemplateService.Api",
            "Endpoints",
            "TemplateEndpoints.cs"));

        Assert.Contains("/api/owner/templates", endpointsSource, StringComparison.Ordinal);
        Assert.Contains(".AllowPlatformScope()", endpointsSource, StringComparison.Ordinal);
        Assert.Contains(".RequireRole(RoleNames.OwnerSuperAdmin)", endpointsSource, StringComparison.Ordinal);
        Assert.Contains(".RequirePermission(PermissionCodes.TemplatesRead)", endpointsSource, StringComparison.Ordinal);
        Assert.Contains("userContext.Roles.Count > 0", endpointsSource, StringComparison.Ordinal);
    }

    private static async Task<TemplateApiFixture> CreateTemplateApiFixtureAsync(IReadOnlyDictionary<string, int> counts)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddTemplateServiceApplication();
        builder.Services.AddSingleton<ITenantTemplateStateRepository>(new FakeCountRepository(counts));
        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseRouting();
        app.UseMiddleware<TemplateService.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<TemplateService.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.UseAuthorization();
        app.MapTemplateEndpoints();

        await app.StartAsync();

        return new TemplateApiFixture(app, app.GetTestClient());
    }

    private static string CreateUnsignedJwt(string role)
    {
        var headerJson = """{"alg":"none","typ":"JWT"}""";
        var payloadJson = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["sub"] = "test-user",
            ["role"] = role
        });

        return $"{EncodeBase64Url(headerJson)}.{EncodeBase64Url(payloadJson)}.";
    }

    private static string EncodeBase64Url(string value)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string FindRepositoryRoot()
    {
        var current = AppContext.BaseDirectory;
        while (!string.IsNullOrWhiteSpace(current))
        {
            if (File.Exists(Path.Combine(current, "backend", "ClinicSaaS.Backend.sln")))
            {
                return current;
            }

            current = Directory.GetParent(current)?.FullName ?? string.Empty;
        }

        throw new InvalidOperationException("Không tìm thấy repository root.");
    }

    private sealed class FakeCountRepository(IReadOnlyDictionary<string, int> counts) : ITenantTemplateStateRepository
    {
        public Task<TemplateApplyResponse> UpsertActiveTemplateAsync(
            Guid tenantId,
            string templateKey,
            string mode,
            string? appliedBy,
            string? reason,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<ActiveTemplateResponse?> GetActiveTemplateAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyDictionary<string, int>> GetActiveTemplateCountsByKeyAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(counts);
        }
    }

    private sealed record TemplateApiFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
