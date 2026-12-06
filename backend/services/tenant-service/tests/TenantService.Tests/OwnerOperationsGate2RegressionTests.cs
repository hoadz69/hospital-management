using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TenantService.Api.Endpoints;
using TenantService.Application;
using TenantService.Application.Operations;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Regression tests bổ sung từ Gate 2 Challenge cho Phase A (OWNER-OPS-API-01) trên Tenant Service.
/// </summary>
public sealed class OwnerOperationsGate2RegressionTests
{
    [Theory]
    [InlineData("GET", "/api/owner/audit-logs")]
    [InlineData("GET", "/api/owner/platform-settings")]
    [InlineData("PUT", "/api/owner/platform-settings")]
    public async Task OwnerOperationsEndpoints_BearerClinicAdminJwtWithSpoofedOwnerHeader_ReturnsForbidden(
        string method,
        string path)
    {
        await using var fixture = await CreateRealPipelineFixtureAsync();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Add("Authorization", $"Bearer {CreateUnsignedJwt(RoleNames.ClinicAdmin)}");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(CreateValidRequest());
        }

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public void AuditPayloadSanitizer_DeeplyNestedJsonElementObjectsAndArrays_CapsAtMaxDepthWithoutOverflow()
    {
        var nestedObjectJson = "{";
        for (var i = 0; i < 40; i++)
        {
            nestedObjectJson += $"\"level{i}\":";
        }

        nestedObjectJson += "\"sk_live_deepSecret999\"";
        nestedObjectJson += new string('}', 40);

        var nestedArrayJson = "{\"items\":" + new string('[', 40) + "\"Bearer deepSecretToken\"" + new string(']', 40) + "}";

        var sanitizedObject = AuditPayloadSanitizer.SanitizeJson(nestedObjectJson, maskPii: true);
        var sanitizedArray = AuditPayloadSanitizer.SanitizeJson(nestedArrayJson, maskPii: true);

        Assert.DoesNotContain("sk_live_deepSecret999", JsonSerializer.Serialize(sanitizedObject), StringComparison.Ordinal);
        Assert.DoesNotContain("deepSecretToken", JsonSerializer.Serialize(sanitizedArray), StringComparison.Ordinal);
    }

    [Fact]
    public void AuditPayloadSanitizer_NullAndNonStringPrimitives_PreservesTypesSafely()
    {
        const string json = """{"nullable":null,"count":42,"ratio":3.14,"enabled":true,"disabled":false,"items":[null,7,false,"sk_live_item"]}""";

        var fromJson = AuditPayloadSanitizer.SanitizeJson(json, maskPii: true);
        Assert.Null(fromJson["nullable"]);
        Assert.Equal(42L, fromJson["count"]);
        Assert.Equal(3.14m, fromJson["ratio"]);
        Assert.Equal(true, fromJson["enabled"]);
        Assert.Equal(false, fromJson["disabled"]);

        var arrayItems = Assert.IsType<object?[]>(fromJson["items"]);
        Assert.Null(arrayItems[0]);
        Assert.Equal(7L, arrayItems[1]);
        Assert.Equal(false, arrayItems[2]);
        Assert.Equal(AuditPayloadSanitizer.RedactedValue, arrayItems[3]);

        var dictInput = new Dictionary<string, object?>
        {
            ["nullable"] = null,
            ["intVal"] = 10,
            ["boolVal"] = true,
            ["decimalVal"] = 99.5m
        };
        var fromDict = AuditPayloadSanitizer.SanitizeDictionary(dictInput, maskPii: true);
        Assert.Null(fromDict["nullable"]);
        Assert.Equal(10, fromDict["intVal"]);
        Assert.Equal(true, fromDict["boolVal"]);
        Assert.Equal(99.5m, fromDict["decimalVal"]);
    }

    [Theory]
    [InlineData("Host=localhost;Password=\"SuperSecret!\";Username=postgres")]
    [InlineData("Password='SingleQuotedSecret'")]
    public void AuditPayloadSanitizer_QuotedConnectionStringPassword_IsRedactedAndDetected(string rawValue)
    {
        Assert.True(AuditPayloadSanitizer.ContainsCredentialMarker(rawValue));

        var sanitized = AuditPayloadSanitizer.SanitizeValue(rawValue, maskPii: true)?.ToString();
        Assert.DoesNotContain("SuperSecret!", sanitized ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain("SingleQuotedSecret", sanitized ?? string.Empty, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("sk_live_123456")]
    [InlineData("Bearer eyJhbGciOiJIUzI1NiJ9")]
    [InlineData("Password=inlineSecret")]
    [InlineData("-----BEGIN RSA PRIVATE KEY-----")]
    public async Task OwnerPlatformSettingsHandler_CredentialMarkersInToggleId_ReturnsValidationError(string toggleId)
    {
        var handler = new OwnerPlatformSettingsHandler(
            new FakePlatformSettingsRepository(),
            new FakeUserContextAccessor());

        var paymentResult = await handler.UpdateAsync(
            CreateValidRequest() with
            {
                PaymentProviders = [new(toggleId, "Stripe", "Card", false, "Safe note")]
            },
            headerActor: null,
            CancellationToken.None);

        var workerResult = await handler.UpdateAsync(
            CreateValidRequest() with
            {
                NotificationWorkers = [new(toggleId, "Email", "Email", true, "Safe note")]
            },
            headerActor: null,
            CancellationToken.None);

        Assert.False(paymentResult.IsSuccess);
        Assert.Contains("paymentProviders[0].id", paymentResult.Error.Details!.Keys);

        Assert.False(workerResult.IsSuccess);
        Assert.Contains("notificationWorkers[0].id", workerResult.Error.Details!.Keys);
    }

    [Theory]
    [InlineData(30, 6)]
    [InlineData(365, 10)]
    public async Task OwnerPlatformSettingsHandler_ValidBoundaryValues_Succeeds(int linearDays, int hipaaYears)
    {
        var handler = new OwnerPlatformSettingsHandler(
            new FakePlatformSettingsRepository(),
            new FakeUserContextAccessor());

        var maxReason = "  " + new string('r', 500) + "  ";
        var result = await handler.UpdateAsync(
            CreateValidRequest() with
            {
                LinearAuditDays = linearDays,
                HipaaArchiveYears = hipaaYears,
                AuditReason = maxReason
            },
            headerActor: null,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(500, result.Value!.LastAuditReason!.Length);
    }

    private static string CreateUnsignedJwt(string role)
    {
        var header = Base64UrlEncode("""{"alg":"none","typ":"JWT"}""");
        var payload = Base64UrlEncode(JsonSerializer.Serialize(new
        {
            sub = "clinic-user-1",
            email = "clinic@smile.vn",
            role,
            tenant_id = "11111111-1111-1111-1111-111111111111"
        }));
        return $"{header}.{payload}.sig";
    }

    private static string Base64UrlEncode(string json)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(json))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static UpdateOwnerPlatformSettingsRequest CreateValidRequest() => new(
        "clinicos.vn",
        "edge.clinicos.vn",
        "_clinicos",
        AutoSslEnabled: true,
        LinearAuditDays: 90,
        HipaaArchiveYears: 6,
        MaskPiiPayload: true,
        RequireAuditReason: true,
        PaymentProviders: [new("pay-vietqr", "VietQR", "QR / Bank", true, "Safe note")],
        NotificationWorkers: [new("notif-email", "Email SMTP", "Email", true, "Safe note")],
        AuditReason: "Kiểm tra boundary");

    private static async Task<RealPipelineFixture> CreateRealPipelineFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Staging" });
        builder.WebHost.UseTestServer();
        builder.Services.AddTenantServiceApplication();
        builder.Services.AddSingleton<IOwnerAuditLogRepository, StubAuditLogRepository>();
        builder.Services.AddSingleton<IOwnerPlatformSettingsRepository, FakePlatformSettingsRepository>();

        var app = builder.Build();
        app.UseRouting();
        app.UseMiddleware<TenantService.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<TenantService.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapOwnerOperationsEndpoints();

        await app.StartAsync();
        return new RealPipelineFixture(app, app.GetTestClient());
    }

    private sealed class StubAuditLogRepository : IOwnerAuditLogRepository
    {
        public Task<OwnerAuditLogListResponse> ListAsync(OwnerAuditLogQuery query, CancellationToken cancellationToken)
            => Task.FromResult(new OwnerAuditLogListResponse([], 0, query.Limit, query.Offset, 0, 0, "tenant-service-db"));

        public Task RecordAsync(OwnerAuditLogWriteModel entry, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed class FakePlatformSettingsRepository : IOwnerPlatformSettingsRepository
    {
        public Task<OwnerPlatformSettingsResponse> GetAsync(CancellationToken cancellationToken)
            => Task.FromResult(new OwnerPlatformSettingsResponse(
                "clinicos.vn",
                "edge.clinicos.vn",
                "_clinicos",
                true,
                90,
                6,
                true,
                true,
                [],
                [],
                DateTimeOffset.UtcNow,
                "system",
                null,
                "tenant-service-db"));

        public Task<OwnerPlatformSettingsResponse> UpdateAsync(
            UpdateOwnerPlatformSettingsRequest request,
            string actor,
            DateTimeOffset now,
            CancellationToken cancellationToken)
            => Task.FromResult(new OwnerPlatformSettingsResponse(
                request.DefaultSubdomainSuffix,
                request.CnameTarget,
                request.TxtVerifyPrefix,
                request.AutoSslEnabled,
                request.LinearAuditDays,
                request.HipaaArchiveYears,
                request.MaskPiiPayload,
                request.RequireAuditReason,
                request.PaymentProviders,
                request.NotificationWorkers,
                now,
                actor,
                request.AuditReason,
                "tenant-service-db"));
    }

    private sealed class FakeUserContextAccessor : IUserContextAccessor
    {
        public ClinicSaaS.Contracts.Security.UserContext Current { get; private set; } =
            ClinicSaaS.Contracts.Security.UserContext.Anonymous;

        public void SetCurrent(ClinicSaaS.Contracts.Security.UserContext userContext)
        {
            Current = userContext;
        }
    }

    private sealed record RealPipelineFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
