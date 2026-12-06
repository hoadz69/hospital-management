using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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
using TenantService.Application.Operations;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit tests và HTTP boundary tests cho <see cref="AuditPayloadSanitizer"/>,
/// <see cref="OwnerAuditLogHandler"/> và <c>GET /api/owner/audit-logs</c>.
/// </summary>
public sealed class OwnerAuditLogTests
{
    [Fact]
    public void SanitizeDictionary_MasksSecretsAndPiiRecursivelyAcrossDictionariesArraysAndJsonElements()
    {
        using var doc = JsonDocument.Parse("""
            {
              "invite_email": "clinic.owner@example.local",
              "nested": {
                "apiKey": "raw-secret-key",
                "authHeader": "Bearer eyJhbGciOiJIUzI1NiJ9.payload.sig",
                "items": [
                  "sk_live_51H1234567890",
                  { "contactEmail": "doc@example.local", "ok": "safe-value" }
                ]
              }
            }
            """);

        var input = new Dictionary<string, object?>
        {
            ["password"] = "PlainPassword123!",
            ["connectionString"] = "Host=localhost;Password=SuperSecret!;Username=postgres",
            ["privateKey"] = "-----BEGIN PRIVATE KEY-----\nMIIEv...\n-----END PRIVATE KEY-----",
            ["cccd"] = "079099001234",
            ["inviteEmail"] = "admin@clinic.local",
            ["arrayItems"] = new object?[]
            {
                "Bearer verySecretJwtTokenValue",
                new Dictionary<string, object?>
                {
                    ["nationalId"] = "123456789",
                    ["note"] = "Password=inlineSecretValue;"
                }
            },
            ["jsonPayload"] = doc.RootElement.Clone()
        };

        var sanitized = AuditPayloadSanitizer.SanitizeDictionary(input, maskPii: true);
        var serialized = JsonSerializer.Serialize(sanitized);

        Assert.Equal(AuditPayloadSanitizer.RedactedValue, sanitized["password"]);
        Assert.Equal(AuditPayloadSanitizer.RedactedValue, sanitized["connectionString"]);
        Assert.Equal(AuditPayloadSanitizer.RedactedValue, sanitized["privateKey"]);
        Assert.Equal(AuditPayloadSanitizer.RedactedValue, sanitized["cccd"]);
        Assert.Equal(AuditPayloadSanitizer.RedactedValue, sanitized["inviteEmail"]);

        Assert.DoesNotContain("PlainPassword123!", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("SuperSecret!", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("MIIEv", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("079099001234", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("admin@clinic.local", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("verySecretJwtTokenValue", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("123456789", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("inlineSecretValue", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("clinic.owner@example.local", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("raw-secret-key", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("eyJhbGciOiJIUzI1NiJ9", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("sk_live_51H1234567890", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("doc@example.local", serialized, StringComparison.Ordinal);
        Assert.Contains("safe-value", serialized, StringComparison.Ordinal);
    }

    [Fact]
    public void SanitizeDictionary_WhenMaskPiiIsFalse_PreservesPiiButStillRedactsSecretsAndCredentialPatterns()
    {
        var input = new Dictionary<string, object?>
        {
            ["secret"] = "top-secret",
            ["token"] = "tok-123",
            ["invite_email"] = "owner@clinic.local",
            ["contactEmail"] = "contact@clinic.local",
            ["banner"] = "Authorization: Bearer mySecretTokenValue123"
        };

        var sanitized = AuditPayloadSanitizer.SanitizeDictionary(input, maskPii: false);

        Assert.Equal(AuditPayloadSanitizer.RedactedValue, sanitized["secret"]);
        Assert.Equal(AuditPayloadSanitizer.RedactedValue, sanitized["token"]);
        Assert.Equal("owner@clinic.local", sanitized["invite_email"]);
        Assert.Equal("contact@clinic.local", sanitized["contactEmail"]);
        Assert.DoesNotContain("mySecretTokenValue123", sanitized["banner"]?.ToString() ?? string.Empty, StringComparison.Ordinal);
        Assert.Contains("[REDACTED]", sanitized["banner"]?.ToString() ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void SanitizeDictionary_RedactsQuotedCredentialAssignmentsAndTruncatedPemHeaders()
    {
        var input = new Dictionary<string, object?>
        {
            ["connDouble"] = "Host=localhost;Password=\"SuperSecret!\";Username=postgres",
            ["connSingle"] = "Host=localhost;Password='SingleQuotedSecret';Pwd=\"AnotherPass\"",
            ["secretQuoted"] = "Secret='my-secret-value';ApiKey=\"my-api-key\";Token=\"my-tok\"",
            ["truncatedPem"] = "-----BEGIN PRIVATE KEY"
        };

        var sanitized = AuditPayloadSanitizer.SanitizeDictionary(input, maskPii: true);
        var serialized = JsonSerializer.Serialize(sanitized);

        Assert.DoesNotContain("SuperSecret!", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("SingleQuotedSecret", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("AnotherPass", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("my-secret-value", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("my-api-key", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("my-tok", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("-----BEGIN PRIVATE KEY", serialized, StringComparison.Ordinal);
        Assert.Equal(AuditPayloadSanitizer.RedactedValue, sanitized["truncatedPem"]);
        Assert.Contains("Password=[REDACTED]", sanitized["connDouble"]?.ToString() ?? string.Empty, StringComparison.Ordinal);
        Assert.Contains("Password=[REDACTED]", sanitized["connSingle"]?.ToString() ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void SanitizeJson_InvalidOrEmptyJson_ReturnsEmptyDictionaryWithoutThrowing()
    {
        Assert.Empty(AuditPayloadSanitizer.SanitizeJson(null, maskPii: true));
        Assert.Empty(AuditPayloadSanitizer.SanitizeJson("", maskPii: true));
        Assert.Empty(AuditPayloadSanitizer.SanitizeJson("{not-valid-json", maskPii: true));
        Assert.Empty(AuditPayloadSanitizer.SanitizeJson("[1,2,3]", maskPii: true));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(201)]
    public async Task HandlerListAsync_InvalidLimit_ReturnsValidationError(int limit)
    {
        var handler = new OwnerAuditLogHandler(new FakeOwnerAuditLogRepository());

        var result = await handler.ListAsync(null, null, null, null, limit, 0, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("audit_logs.validation", result.Error.Code);
        Assert.Contains("limit", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task HandlerListAsync_NegativeOffset_ReturnsValidationError()
    {
        var handler = new OwnerAuditLogHandler(new FakeOwnerAuditLogRepository());

        var result = await handler.ListAsync(null, null, null, null, 20, -1, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("audit_logs.validation", result.Error.Code);
        Assert.Contains("offset", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task HandlerListAsync_InvalidSeverity_ReturnsValidationError()
    {
        var handler = new OwnerAuditLogHandler(new FakeOwnerAuditLogRepository());

        var result = await handler.ListAsync("fatal", null, null, null, 20, 0, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("audit_logs.validation", result.Error.Code);
        Assert.Contains("severity", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task HandlerListAsync_NormalizesAllFiltersAndDefaultPagination()
    {
        var repository = new FakeOwnerAuditLogRepository();
        var handler = new OwnerAuditLogHandler(repository);

        var result = await handler.ListAsync("ALL", " all ", "all", "  domain  ", null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(repository.LastQuery);
        Assert.Null(repository.LastQuery.Severity);
        Assert.Null(repository.LastQuery.Action);
        Assert.Null(repository.LastQuery.Tenant);
        Assert.Equal("domain", repository.LastQuery.Search);
        Assert.Equal(50, repository.LastQuery.Limit);
        Assert.Equal(0, repository.LastQuery.Offset);
    }

    [Fact]
    public void MapOwnerOperationsEndpoints_AuditLogsMetadataIsPlatformScopedAndSecured()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Staging" });
        builder.Services.AddTenantServiceApplication();
        builder.Services.AddSingleton<IOwnerAuditLogRepository, FakeOwnerAuditLogRepository>();
        builder.Services.AddSingleton<IOwnerPlatformSettingsRepository, FakePlatformSettingsRepo>();
        var app = builder.Build();

        app.MapOwnerOperationsEndpoints();

        var endpoint = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .Single(candidate => candidate.RoutePattern.RawText == "/api/owner/audit-logs");

        var scopeMetadata = endpoint.Metadata.GetMetadata<TenantScopeMetadata>();
        var roleMetadata = endpoint.Metadata.GetMetadata<RequiredRoleMetadata>();
        var permissionMetadata = endpoint.Metadata.GetMetadata<RequiredPermissionMetadata>();

        Assert.NotNull(scopeMetadata);
        Assert.Equal(TenantEndpointScope.Platform, scopeMetadata.Scope);
        Assert.NotNull(roleMetadata);
        Assert.Contains(RoleNames.OwnerSuperAdmin, roleMetadata.Roles);
        Assert.NotNull(permissionMetadata);
        Assert.Contains(PermissionCodes.AuditLogsRead, permissionMetadata.Permissions);
    }

    [Fact]
    public async Task GetAuditLogs_SpoofedHeaderWithNonOwnerAuthenticatedRole_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync(new UserContext(
            "clinic-user-1",
            "clinic@example.local",
            null,
            [RoleNames.ClinicAdmin],
            [PermissionCodes.AuditLogsRead],
            IsAuthenticated: true,
            "test-jwt"));

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/owner/audit-logs");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAuditLogs_SpoofedClinicRoleHeaderEvenWithOwnerHeader_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync(UserContext.Anonymous);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/owner/audit-logs");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAuditLogs_AnonymousWithoutOwnerHeader_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync(UserContext.Anonymous);

        using var response = await fixture.Client.GetAsync("/api/owner/audit-logs");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAuditLogs_AnonymousWithValidOwnerHeader_ReturnsFilteredCountsAndSanitizedItems()
    {
        await using var fixture = await CreateFixtureAsync(UserContext.Anonymous);
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/owner/audit-logs?severity=critical&limit=10&offset=0");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<OwnerAuditLogListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("tenant-service-db", body.Source);
        Assert.Equal(1, body.Total);
        Assert.Equal(1, body.CriticalCount);
        Assert.Equal(1, body.PiiAccessCount);
        Assert.Single(body.Items);
        Assert.Equal(AuditPayloadSanitizer.RedactedValue, body.Items[0].Payload["invite_email"]?.ToString());
    }

    [Fact]
    public async Task GetAuditLogs_AuthenticatedOwnerWithoutHeader_ReturnsOk()
    {
        await using var fixture = await CreateFixtureAsync(new UserContext(
            "owner-1",
            "owner@clinicos.vn",
            null,
            [RoleNames.OwnerSuperAdmin],
            [PermissionCodes.AuditLogsRead],
            IsAuthenticated: true,
            "test-jwt"));

        using var response = await fixture.Client.GetAsync("/api/owner/audit-logs");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<OperationsEndpointFixture> CreateFixtureAsync(UserContext userContext)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Staging" });
        builder.WebHost.UseTestServer();
        builder.Services.AddTenantServiceApplication();
        builder.Services.AddSingleton<IOwnerAuditLogRepository, FakeOwnerAuditLogRepository>();
        builder.Services.AddSingleton<IOwnerPlatformSettingsRepository, FakePlatformSettingsRepo>();
        var app = builder.Build();

        app.UseRouting();
        app.Use(async (context, next) =>
        {
            context.RequestServices.GetRequiredService<IUserContextAccessor>().SetCurrent(userContext);
            await next();
        });
        app.MapOwnerOperationsEndpoints();

        await app.StartAsync();
        return new OperationsEndpointFixture(app, app.GetTestClient());
    }

    private sealed record OperationsEndpointFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }

    private sealed class FakeOwnerAuditLogRepository : IOwnerAuditLogRepository
    {
        public OwnerAuditLogQuery? LastQuery { get; private set; }

        public Task<OwnerAuditLogListResponse> ListAsync(
            OwnerAuditLogQuery query,
            CancellationToken cancellationToken)
        {
            LastQuery = query;
            var payload = AuditPayloadSanitizer.SanitizeDictionary(
                new Dictionary<string, object?>
                {
                    ["invite_email"] = "admin@clinic.local",
                    ["reason"] = "Kiểm tra bảo mật"
                },
                maskPii: true);
            var items = new[]
            {
                new OwnerAuditLogEntryResponse(
                    Guid.NewGuid().ToString(),
                    DateTimeOffset.UtcNow,
                    "tenant.pii_export",
                    "Truy xuất dữ liệu kiểm toán",
                    query.Severity ?? "critical",
                    null,
                    "platform",
                    "Platform",
                    "owner@clinicos.vn",
                    RoleNames.OwnerSuperAdmin,
                    "corr-1",
                    "90d-linear",
                    "Kiểm tra nhật ký kiểm toán",
                    payload)
            };

            return Task.FromResult(new OwnerAuditLogListResponse(
                items,
                Total: 1,
                query.Limit,
                query.Offset,
                CriticalCount: 1,
                PiiAccessCount: 1,
                "tenant-service-db"));
        }

        public Task RecordAsync(OwnerAuditLogWriteModel entry, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed class FakePlatformSettingsRepo : IOwnerPlatformSettingsRepository
    {
        public Task<OwnerPlatformSettingsResponse> GetAsync(CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<OwnerPlatformSettingsResponse> UpdateAsync(
            UpdateOwnerPlatformSettingsRequest request,
            string actor,
            DateTimeOffset now,
            CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }
}
