using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Notifications;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NotificationService.Api.Endpoints;
using NotificationService.Application;
using NotificationService.Application.Notifications;
using Xunit;

namespace NotificationService.Tests;

/// <summary>
/// HTTP boundary tests xac nhan <see cref="TenantContextMiddleware"/> va tenant scope cho Notification Service.
/// </summary>
public sealed class NotificationEndpointTenantContextTests
{
    [Fact]
    public async Task NotificationsRoute_MissingTenantHeader_ReturnsBadRequest()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/tenants/{tenantId}/notifications");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task NotificationsRoute_MismatchedTenantHeader_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{routeTenantId}/notifications");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task NotificationsRoute_PatientRole_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/notifications");
        request.Headers.Add("Authorization", $"Bearer {BuildUnsignedJwt(tenantId, "patient")}");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task NotificationsRoute_ValidTenantHeaderAndClinicAdminRole_ReturnsOk()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/notifications");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantNotificationInboxResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Empty(body.Items);
        Assert.Equal(0, body.Total);
    }

    private static string BuildUnsignedJwt(Guid tenantId, string role)
    {
        static string Encode(object payload) =>
            Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload)))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

        return $"{Encode(new { alg = "none", typ = "JWT" })}.{Encode(new { sub = Guid.NewGuid(), tenant_id = tenantId, role })}.";
    }

    private static async Task<NotificationFixture> CreateFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddNotificationServiceApplication();
        builder.Services.AddSingleton<ITenantNotificationRepository, StubNotificationRepository>();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        var app = builder.Build();

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapTenantNotificationEndpoints();

        await app.StartAsync();
        return new NotificationFixture(app, app.GetTestClient());
    }

    private sealed record NotificationFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }

    private sealed class StubNotificationRepository : ITenantNotificationRepository
    {
        public Task<TenantNotificationInboxQueryResult> ListInboxAsync(
            Guid tenantId, string? type, bool unreadOnly, int limit, CancellationToken cancellationToken)
            => Task.FromResult(new TenantNotificationInboxQueryResult([], 0, 0));

        public Task<int> MarkReadAsync(
            Guid tenantId, IReadOnlyCollection<Guid>? notificationIds, DateTimeOffset readAtUtc, string auditReason, string? actorId, string? correlationId, CancellationToken cancellationToken)
            => Task.FromResult(0);

        public Task<TenantNotificationPreferencesQueryResult> ListPreferencesAsync(
            Guid tenantId, int limit, CancellationToken cancellationToken)
            => Task.FromResult(new TenantNotificationPreferencesQueryResult([], new TenantNotificationQuietHoursPreference(false, "22:00", "07:00"), "realtime"));

        public Task<int> UpsertPreferencesAsync(
            Guid tenantId, IReadOnlyList<TenantNotificationPreferenceItem> items, TenantNotificationQuietHoursPreference quietHours, string digestMode, DateTimeOffset updatedAtUtc, string auditReason, string? actorId, string? correlationId, CancellationToken cancellationToken)
            => Task.FromResult(items.Count);

        public Task<TenantNotificationTestProbeResponse> RegisterTestProbeAsync(
            Guid tenantId, TenantNotificationTestProbeResponse probe, string auditReason, string? actorId, string? correlationId, CancellationToken cancellationToken)
            => Task.FromResult(probe);

        public Task<TenantNotificationTestProbeQueryResult> ListTestProbesAsync(
            Guid tenantId, int limit, CancellationToken cancellationToken)
            => Task.FromResult(new TenantNotificationTestProbeQueryResult([], 0));

        public Task<TenantNotificationDeliveryOutboxQueryResult> ListDeliveryOutboxAsync(
            Guid tenantId, int limit, string? status, string? channel, string? digestMode, string? createdWindow, string? eventId, string? quietHoursState, string? sourceType, Guid? sourceId, string? deliveryCorrelationId, string? deliveryActorId, string? lastErrorState, string? claimState, string? completionState, string? providerReferenceState, string? retryState, string? cancelState, CancellationToken cancellationToken)
            => Task.FromResult(new TenantNotificationDeliveryOutboxQueryResult([], 0));

        public Task<TenantNotificationDeliveryOutboxSummaryResponse> GetDeliveryOutboxSummaryAsync(
            Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult(new TenantNotificationDeliveryOutboxSummaryResponse(tenantId, 0, 0, 0, 0, 0, 0, null, null, "read-model"));

        public Task<TenantNotificationDeliveryOutboxItem?> GetDeliveryOutboxAsync(
            Guid tenantId, Guid outboxId, CancellationToken cancellationToken)
            => Task.FromResult<TenantNotificationDeliveryOutboxItem?>(null);

        public Task<TenantNotificationDeliveryOutboxDetailResponse?> GetDeliveryOutboxDetailAsync(
            Guid tenantId, Guid outboxId, CancellationToken cancellationToken)
            => Task.FromResult<TenantNotificationDeliveryOutboxDetailResponse?>(null);

        public Task<TenantNotificationDeliveryOutboxItem?> RetryDeliveryOutboxAsync(
            Guid tenantId, Guid outboxId, string requestedBy, string reason, CancellationToken cancellationToken)
            => Task.FromResult<TenantNotificationDeliveryOutboxItem?>(null);

        public Task<TenantNotificationDeliveryOutboxItem?> CancelDeliveryOutboxAsync(
            Guid tenantId, Guid outboxId, string requestedBy, string reason, CancellationToken cancellationToken)
            => Task.FromResult<TenantNotificationDeliveryOutboxItem?>(null);
    }
}
