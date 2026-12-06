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
using TenantService.Application.Operations;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit tests và HTTP boundary tests cho <see cref="OwnerPlatformSettingsHandler"/>
/// và endpoints <c>/api/owner/platform-settings</c>.
/// </summary>
public sealed class OwnerPlatformSettingsTests
{
    [Fact]
    public async Task UpdateAsync_ValidRequest_NormalizesFieldsAndResolvesActorFromEmailFirst()
    {
        var repository = new FakeOwnerPlatformSettingsRepository();
        var accessor = new FakeUserContextAccessor(new UserContext(
            "owner-user-1",
            "owner.lead@clinicos.vn",
            null,
            [RoleNames.OwnerSuperAdmin],
            [PermissionCodes.PlatformSettingsWrite],
            IsAuthenticated: true,
            "test-jwt"));
        var handler = new OwnerPlatformSettingsHandler(repository, accessor);

        var request = CreateValidRequest() with
        {
            DefaultSubdomainSuffix = "  CLINIC.VN ",
            CnameTarget = " EDGE.CLINIC.VN ",
            TxtVerifyPrefix = " _CLINIC_VERIFY ",
            AuditReason = "  Cập nhật domain chuẩn mới  "
        };

        var result = await handler.UpdateAsync(request, "fallback-actor", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("owner.lead@clinicos.vn", repository.LastActor);
        Assert.Equal("clinic.vn", repository.LastRequest!.DefaultSubdomainSuffix);
        Assert.Equal("edge.clinic.vn", repository.LastRequest.CnameTarget);
        Assert.Equal("_clinic_verify", repository.LastRequest.TxtVerifyPrefix);
        Assert.Equal("Cập nhật domain chuẩn mới", repository.LastRequest.AuditReason);
    }

    [Fact]
    public async Task UpdateAsync_AnonymousWithoutHeaderActor_FallsBackSafelyToOwnerSuperAdmin()
    {
        var repository = new FakeOwnerPlatformSettingsRepository();
        var accessor = new FakeUserContextAccessor(UserContext.Anonymous);
        var handler = new OwnerPlatformSettingsHandler(repository, accessor);

        var result = await handler.UpdateAsync(CreateValidRequest(), headerActor: null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(OwnerPlatformSettingsHandler.DefaultFallbackActor, repository.LastActor);
    }

    [Theory]
    [InlineData("https://clinicos.vn")]
    [InlineData("clinicos.vn/path")]
    [InlineData("localhost")]
    [InlineData("")]
    public async Task UpdateAsync_InvalidSubdomainSuffix_ReturnsValidationError(string suffix)
    {
        var handler = new OwnerPlatformSettingsHandler(
            new FakeOwnerPlatformSettingsRepository(),
            new FakeUserContextAccessor(UserContext.Anonymous));

        var result = await handler.UpdateAsync(
            CreateValidRequest() with { DefaultSubdomainSuffix = suffix },
            null,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("platform_settings.validation", result.Error.Code);
        Assert.Contains("defaultSubdomainSuffix", result.Error.Details!.Keys);
    }

    [Theory]
    [InlineData("edge")]
    [InlineData("http://edge.clinicos.vn")]
    [InlineData("")]
    public async Task UpdateAsync_InvalidCnameTarget_ReturnsValidationError(string cnameTarget)
    {
        var handler = new OwnerPlatformSettingsHandler(
            new FakeOwnerPlatformSettingsRepository(),
            new FakeUserContextAccessor(UserContext.Anonymous));

        var result = await handler.UpdateAsync(
            CreateValidRequest() with { CnameTarget = cnameTarget },
            null,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("platform_settings.validation", result.Error.Code);
        Assert.Contains("cnameTarget", result.Error.Details!.Keys);
    }

    [Theory]
    [InlineData("-invalid")]
    [InlineData("has space")]
    [InlineData("")]
    public async Task UpdateAsync_InvalidTxtVerifyPrefix_ReturnsValidationError(string prefix)
    {
        var handler = new OwnerPlatformSettingsHandler(
            new FakeOwnerPlatformSettingsRepository(),
            new FakeUserContextAccessor(UserContext.Anonymous));

        var result = await handler.UpdateAsync(
            CreateValidRequest() with { TxtVerifyPrefix = prefix },
            null,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("platform_settings.validation", result.Error.Code);
        Assert.Contains("txtVerifyPrefix", result.Error.Details!.Keys);
    }

    [Theory]
    [InlineData(29)]
    [InlineData(366)]
    public async Task UpdateAsync_LinearAuditDaysOutOfRange_ReturnsValidationError(int days)
    {
        var handler = new OwnerPlatformSettingsHandler(
            new FakeOwnerPlatformSettingsRepository(),
            new FakeUserContextAccessor(UserContext.Anonymous));

        var result = await handler.UpdateAsync(
            CreateValidRequest() with { LinearAuditDays = days },
            null,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("platform_settings.validation", result.Error.Code);
        Assert.Contains("linearAuditDays", result.Error.Details!.Keys);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(11)]
    public async Task UpdateAsync_HipaaArchiveYearsOutOfRange_ReturnsValidationError(int years)
    {
        var handler = new OwnerPlatformSettingsHandler(
            new FakeOwnerPlatformSettingsRepository(),
            new FakeUserContextAccessor(UserContext.Anonymous));

        var result = await handler.UpdateAsync(
            CreateValidRequest() with { HipaaArchiveYears = years },
            null,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("platform_settings.validation", result.Error.Code);
        Assert.Contains("hipaaArchiveYears", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task UpdateAsync_BlankOrOversizedAuditReason_ReturnsValidationError()
    {
        var handler = new OwnerPlatformSettingsHandler(
            new FakeOwnerPlatformSettingsRepository(),
            new FakeUserContextAccessor(UserContext.Anonymous));

        var blankResult = await handler.UpdateAsync(
            CreateValidRequest() with { AuditReason = "   " },
            null,
            CancellationToken.None);
        var longResult = await handler.UpdateAsync(
            CreateValidRequest() with { AuditReason = new string('a', 501) },
            null,
            CancellationToken.None);

        Assert.False(blankResult.IsSuccess);
        Assert.Contains("auditReason", blankResult.Error.Details!.Keys);
        Assert.False(longResult.IsSuccess);
        Assert.Contains("auditReason", longResult.Error.Details!.Keys);
    }

    [Theory]
    [InlineData("Using key sk_live_123456789")]
    [InlineData("Header Bearer eyJhbGciOiJIUzI1NiJ9")]
    [InlineData("-----BEGIN RSA PRIVATE KEY-----")]
    [InlineData("Password=secretValue123")]
    public async Task UpdateAsync_CredentialMarkerInProviderOrWorkerModeNote_ReturnsValidationError(string modeNote)
    {
        var handler = new OwnerPlatformSettingsHandler(
            new FakeOwnerPlatformSettingsRepository(),
            new FakeUserContextAccessor(UserContext.Anonymous));

        var paymentRequest = CreateValidRequest() with
        {
            PaymentProviders = [new("pay-stripe", "Stripe", "Card", false, modeNote)]
        };
        var workerRequest = CreateValidRequest() with
        {
            NotificationWorkers = [new("notif-email", "Email SMTP", "Email", true, modeNote)]
        };

        var paymentResult = await handler.UpdateAsync(paymentRequest, null, CancellationToken.None);
        var workerResult = await handler.UpdateAsync(workerRequest, null, CancellationToken.None);

        Assert.False(paymentResult.IsSuccess);
        Assert.Equal("platform_settings.validation", paymentResult.Error.Code);
        Assert.Contains("paymentProviders[0].modeNote", paymentResult.Error.Details!.Keys);

        Assert.False(workerResult.IsSuccess);
        Assert.Equal("platform_settings.validation", workerResult.Error.Code);
        Assert.Contains("notificationWorkers[0].modeNote", workerResult.Error.Details!.Keys);
    }

    [Fact]
    public void MapOwnerOperationsEndpoints_PlatformSettingsMetadataIsPlatformScopedAndSecured()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Staging" });
        builder.Services.AddTenantServiceApplication();
        builder.Services.AddSingleton<IOwnerAuditLogRepository, ThrowingAuditRepo>();
        builder.Services.AddSingleton<IOwnerPlatformSettingsRepository, FakeOwnerPlatformSettingsRepository>();
        var app = builder.Build();

        app.MapOwnerOperationsEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(ep => ep.RoutePattern.RawText == "/api/owner/platform-settings")
            .ToArray();

        Assert.Equal(2, endpoints.Length);
        foreach (var endpoint in endpoints)
        {
            var scopeMetadata = endpoint.Metadata.GetMetadata<TenantScopeMetadata>();
            var roleMetadata = endpoint.Metadata.GetMetadata<RequiredRoleMetadata>();
            var permissionMetadata = endpoint.Metadata.GetMetadata<RequiredPermissionMetadata>();

            Assert.NotNull(scopeMetadata);
            Assert.Equal(TenantEndpointScope.Platform, scopeMetadata.Scope);
            Assert.NotNull(roleMetadata);
            Assert.Contains(RoleNames.OwnerSuperAdmin, roleMetadata.Roles);
            Assert.NotNull(permissionMetadata);
        }
    }

    [Fact]
    public async Task PutPlatformSettings_SpoofedOwnerHeaderWithClinicRole_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync(new UserContext(
            "clinic-1",
            "clinic@example.local",
            null,
            [RoleNames.ClinicAdmin],
            [PermissionCodes.PlatformSettingsWrite],
            IsAuthenticated: true,
            "test-jwt"));

        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/owner/platform-settings")
        {
            Content = JsonContent.Create(CreateValidRequest())
        };
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAndPutPlatformSettings_ValidOwnerRole_RoundTripsSettingsAndFallbackActor()
    {
        await using var fixture = await CreateFixtureAsync(UserContext.Anonymous);

        using var getRequest = new HttpRequestMessage(HttpMethod.Get, "/api/owner/platform-settings");
        getRequest.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        using var getResponse = await fixture.Client.SendAsync(getRequest);
        var current = await getResponse.Content.ReadFromJsonAsync<OwnerPlatformSettingsResponse>();

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.NotNull(current);
        Assert.Equal("clinicos.vn", current.DefaultSubdomainSuffix);
        Assert.Equal("tenant-service-db", current.Source);

        using var putRequest = new HttpRequestMessage(HttpMethod.Put, "/api/owner/platform-settings")
        {
            Content = JsonContent.Create(CreateValidRequest() with
            {
                LinearAuditDays = 180,
                HipaaArchiveYears = 7,
                AuditReason = "Tăng thời gian lưu trữ theo kiểm toán quý."
            })
        };
        putRequest.Headers.Add("X-Owner-Role", "OwnerSuperAdmin");
        using var putResponse = await fixture.Client.SendAsync(putRequest);
        var updated = await putResponse.Content.ReadFromJsonAsync<OwnerPlatformSettingsResponse>();

        Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);
        Assert.NotNull(updated);
        Assert.Equal(180, updated.LinearAuditDays);
        Assert.Equal(7, updated.HipaaArchiveYears);
        Assert.Equal(OwnerPlatformSettingsHandler.DefaultFallbackActor, updated.UpdatedBy);
        Assert.Equal("Tăng thời gian lưu trữ theo kiểm toán quý.", updated.LastAuditReason);
    }

    [Fact]
    public async Task PutPlatformSettings_InvalidPayload_ReturnsBadRequest()
    {
        await using var fixture = await CreateFixtureAsync(UserContext.Anonymous);
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/owner/platform-settings")
        {
            Content = JsonContent.Create(CreateValidRequest() with { AuditReason = "" })
        };
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static UpdateOwnerPlatformSettingsRequest CreateValidRequest()
    {
        return new UpdateOwnerPlatformSettingsRequest(
            "clinicos.vn",
            "edge.clinicos.vn",
            "_clinicos",
            AutoSslEnabled: true,
            LinearAuditDays: 90,
            HipaaArchiveYears: 6,
            MaskPiiPayload: true,
            RequireAuditReason: true,
            PaymentProviders:
            [
                new("pay-vietqr", "VietQR", "QR / Bank", true, "Chuyển khoản tĩnh")
            ],
            NotificationWorkers:
            [
                new("notif-email", "Email SMTP", "Email", true, "Worker nội bộ")
            ],
            AuditReason: "Cập nhật cấu hình vận hành định kỳ.");
    }

    private static async Task<SettingsEndpointFixture> CreateFixtureAsync(UserContext userContext)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Staging" });
        builder.WebHost.UseTestServer();
        builder.Services.AddTenantServiceApplication();
        builder.Services.AddSingleton<IOwnerAuditLogRepository, ThrowingAuditRepo>();
        builder.Services.AddSingleton<IOwnerPlatformSettingsRepository, FakeOwnerPlatformSettingsRepository>();
        var app = builder.Build();

        app.UseRouting();
        app.Use(async (context, next) =>
        {
            context.RequestServices.GetRequiredService<IUserContextAccessor>().SetCurrent(userContext);
            await next();
        });
        app.MapOwnerOperationsEndpoints();

        await app.StartAsync();
        return new SettingsEndpointFixture(app, app.GetTestClient());
    }

    private sealed record SettingsEndpointFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }

    private sealed class FakeOwnerPlatformSettingsRepository : IOwnerPlatformSettingsRepository
    {
        private OwnerPlatformSettingsResponse _current = new(
            "clinicos.vn",
            "edge.clinicos.vn",
            "_clinicos",
            true,
            90,
            6,
            true,
            true,
            [new("pay-vietqr", "VietQR", "QR / Bank", true, "Chuyển khoản tĩnh")],
            [new("notif-email", "Email SMTP", "Email", true, "Worker nội bộ")],
            DateTimeOffset.UtcNow,
            "system.bootstrap",
            "Khởi tạo mặc định",
            "tenant-service-db");

        public UpdateOwnerPlatformSettingsRequest? LastRequest { get; private set; }

        public string? LastActor { get; private set; }

        public Task<OwnerPlatformSettingsResponse> GetAsync(CancellationToken cancellationToken)
            => Task.FromResult(_current);

        public Task<OwnerPlatformSettingsResponse> UpdateAsync(
            UpdateOwnerPlatformSettingsRequest request,
            string actor,
            DateTimeOffset now,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            LastActor = actor;
            _current = new OwnerPlatformSettingsResponse(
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
                "tenant-service-db");
            return Task.FromResult(_current);
        }
    }

    private sealed class FakeUserContextAccessor(UserContext current) : IUserContextAccessor
    {
        public UserContext Current { get; private set; } = current;

        public void SetCurrent(UserContext userContext)
        {
            Current = userContext;
        }
    }

    private sealed class ThrowingAuditRepo : IOwnerAuditLogRepository
    {
        public Task<OwnerAuditLogListResponse> ListAsync(OwnerAuditLogQuery query, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task RecordAsync(OwnerAuditLogWriteModel entry, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }
}
