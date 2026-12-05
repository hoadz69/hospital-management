using System.Net;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RealtimeGateway.Api.Hubs;
using RealtimeGateway.Application;
using RealtimeGateway.Application.Realtime;
using RealtimeGateway.Domain.Events;
using RealtimeGateway.Infrastructure;
using RealtimeGateway.Infrastructure.Realtime;
using Xunit;

namespace RealtimeGateway.Tests;

/// <summary>
/// Unit test cho RealtimeGateway kiểm tra tenant guard, role validation, publish đúng tenant group và SignalR pipeline.
/// </summary>
public sealed class RealtimeGatewayTests
{
    /// <summary>
    /// Xác nhận validator chặn yêu cầu đăng ký kênh realtime khi thiếu hoặc rỗng TenantId.
    /// </summary>
    [Fact]
    public void SubscriptionValidator_EmptyTenantId_ReturnsValidationFailure()
    {
        var validator = new ClinicRealtimeSubscriptionValidator();

        var result = validator.Validate(Guid.Empty, RoleNames.ClinicAdmin);

        Assert.False(result.IsSuccess);
        Assert.Equal("realtime.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains("tenantId", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận validator chặn vai trò rỗng hoặc không nằm trong danh sách role hợp lệ.
    /// </summary>
    /// <param name="invalidRole">Vai trò không hợp lệ cần kiểm tra.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("guest.anonymous")]
    [InlineData(RoleNames.PublicTenant)]
    public void SubscriptionValidator_InvalidRole_ReturnsValidationFailure(string? invalidRole)
    {
        var validator = new ClinicRealtimeSubscriptionValidator();

        var result = validator.Validate(Guid.NewGuid(), invalidRole);

        Assert.False(result.IsSuccess);
        Assert.Equal("realtime.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains("role", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận validator chấp nhận các vai trò hợp lệ và trả về đúng tên tenant group chuẩn hóa.
    /// </summary>
    /// <param name="role">Vai trò hợp lệ thuộc contract RBAC.</param>
    [Theory]
    [InlineData(RoleNames.OwnerSuperAdmin)]
    [InlineData(RoleNames.ClinicAdmin)]
    public void SubscriptionValidator_ValidTenantAndRole_ReturnsExpectedTenantGroup(string role)
    {
        var validator = new ClinicRealtimeSubscriptionValidator();
        var tenantId = Guid.NewGuid();

        var result = validator.Validate(tenantId, role);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal(role, result.Value.Role);
        Assert.Equal(TenantRealtimeGroup.ForTenant(tenantId), result.Value.TenantGroup);
    }

    /// <summary>
    /// Xác nhận yêu cầu join kênh bị từ chối khi kết nối không có tenant context hoặc tenant yêu cầu khác tenant của kết nối.
    /// </summary>
    [Fact]
    public void SubscriptionValidator_JoinWithMissingOrMismatchedConnectionTenant_ReturnsValidationFailure()
    {
        var validator = new ClinicRealtimeSubscriptionValidator();
        var requestedTenantId = Guid.NewGuid();

        var missingContext = validator.ValidateJoin(Guid.Empty, requestedTenantId, RoleNames.ClinicAdmin);
        var crossTenant = validator.ValidateJoin(Guid.NewGuid(), requestedTenantId, RoleNames.ClinicAdmin);

        Assert.False(missingContext.IsSuccess);
        Assert.Contains("tenantId", missingContext.Error.Details!.Keys);
        Assert.False(crossTenant.IsSuccess);
        Assert.Contains("tenantId", crossTenant.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận yêu cầu join kênh hợp lệ khi tenant yêu cầu trùng tenant context của kết nối.
    /// </summary>
    [Fact]
    public void SubscriptionValidator_JoinWithMatchingConnectionTenant_ReturnsTenantGroup()
    {
        var validator = new ClinicRealtimeSubscriptionValidator();
        var tenantId = Guid.NewGuid();

        var result = validator.ValidateJoin(tenantId, tenantId, RoleNames.ClinicAdmin);

        Assert.True(result.IsSuccess);
        Assert.Equal(TenantRealtimeGroup.ForTenant(tenantId), result.Value!.TenantGroup);
    }

    /// <summary>
    /// Xác nhận InMemoryClinicRealtimePublisher phát sự kiện vào đúng tenant group và cô lập hoàn toàn giữa các tenant.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra publish và tenant isolation.</returns>
    [Fact]
    public async Task InMemoryPublisher_ValidEnvelopes_PublishesToIsolatedTenantGroups()
    {
        var publisher = new InMemoryClinicRealtimePublisher();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var appointmentEvent = ClinicRealtimeEnvelope.Create(
            tenantA,
            ClinicRealtimeEventNames.AppointmentUpdated,
            new { appointmentId = Guid.NewGuid(), status = "confirmed" },
            correlationId: "corr-rt-01");
        var notificationEvent = ClinicRealtimeEnvelope.Create(
            tenantA,
            ClinicRealtimeEventNames.NotificationCreated,
            new { title = "Lich hen moi" },
            correlationId: "corr-rt-02");
        var kpiEvent = ClinicRealtimeEnvelope.Create(
            tenantB,
            ClinicRealtimeEventNames.DashboardKpiRefreshed,
            new { totalAppointments = 42 },
            correlationId: "corr-rt-03");

        var groupA1 = await publisher.PublishAsync(appointmentEvent, CancellationToken.None);
        var groupA2 = await publisher.PublishAsync(notificationEvent, CancellationToken.None);
        var groupB = await publisher.PublishAsync(kpiEvent, CancellationToken.None);

        Assert.Equal(TenantRealtimeGroup.ForTenant(tenantA), groupA1);
        Assert.Equal(TenantRealtimeGroup.ForTenant(tenantA), groupA2);
        Assert.Equal(TenantRealtimeGroup.ForTenant(tenantB), groupB);

        var tenantAMessages = publisher.GetPublishedForTenant(tenantA);
        var tenantBMessages = publisher.GetPublishedForTenant(tenantB);

        Assert.Equal(2, tenantAMessages.Count);
        Assert.All(tenantAMessages, message => Assert.Equal(tenantA, message.TenantId));
        Assert.Equal(ClinicRealtimeEventNames.AppointmentUpdated, tenantAMessages[0].EventName);
        Assert.Equal(ClinicRealtimeEventNames.NotificationCreated, tenantAMessages[1].EventName);

        var singleTenantB = Assert.Single(tenantBMessages);
        Assert.Equal(tenantB, singleTenantB.TenantId);
        Assert.Equal(ClinicRealtimeEventNames.DashboardKpiRefreshed, singleTenantB.EventName);
    }

    /// <summary>
    /// Xác nhận ClinicRealtimeEnvelope chặn tenantId rỗng và tên sự kiện ngoài whitelist được hỗ trợ.
    /// </summary>
    [Fact]
    public void EnvelopeFactory_EmptyTenantOrUnsupportedEvent_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            ClinicRealtimeEnvelope.Create(Guid.Empty, ClinicRealtimeEventNames.AppointmentUpdated));

        Assert.Throws<ArgumentException>(() =>
            ClinicRealtimeEnvelope.Create(Guid.NewGuid(), "unknown.event"));
    }

    /// <summary>
    /// Xác nhận SignalR negotiate endpoint chặn request thiếu X-Tenant-Id bằng HTTP 400 qua TenantContextMiddleware.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra HTTP status code trên TestServer.</returns>
    [Fact]
    public async Task SignalRHubNegotiate_MissingTenantHeader_ReturnsBadRequest()
    {
        await using var fixture = await CreateGatewayFixtureAsync();

        using var missingTenantResponse = await fixture.Client.PostAsync(
            "/hubs/clinic-events/negotiate?negotiateVersion=1",
            content: null);

        Assert.Equal(HttpStatusCode.BadRequest, missingTenantResponse.StatusCode);

        using var validTenantRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "/hubs/clinic-events/negotiate?negotiateVersion=1");
        validTenantRequest.Headers.Add(TenantContextMiddleware.TenantHeaderName, Guid.NewGuid().ToString());
        validTenantRequest.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var validTenantResponse = await fixture.Client.SendAsync(validTenantRequest);
        Assert.Equal(HttpStatusCode.OK, validTenantResponse.StatusCode);
    }

    private static async Task<RealtimeGatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddRealtimeGatewayApplication();
        builder.Services.AddRealtimeGatewayInfrastructure();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSignalR();
        builder.Services.AddHealthChecks();

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapHealthChecks("/health").AllowPlatformScope();
        app.MapHub<ClinicEventsHub>("/hubs/clinic-events").RequireTenantContext();

        await app.StartAsync();
        return new RealtimeGatewayFixture(app, app.GetTestClient());
    }

    private sealed record RealtimeGatewayFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
