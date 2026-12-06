using ClinicSaaS.BuildingBlocks.Realtime;
using ClinicSaaS.Contracts.Notifications;
using ClinicSaaS.Contracts.Realtime;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NotificationService.Application.Notifications;
using Xunit;

namespace NotificationService.Tests;

/// <summary>
/// Kiểm thử phát sự kiện <c>notification.created</c> từ <see cref="TenantNotificationHandler"/> và cơ chế resilient dispatcher.
/// </summary>
public sealed class NotificationRealtimeDispatchTests
{
    [Fact]
    public async Task RegisterTestProbeAsync_ValidRequest_DispatchesNotificationCreated()
    {
        var repository = new InMemoryProbeNotificationRepository();
        var dispatcher = new RecordingRealtimeDispatcher();
        var handler = new TenantNotificationHandler(repository, dispatcher);
        var tenantId = Guid.NewGuid();

        var result = await handler.RegisterTestProbeAsync(
            tenantId,
            new RegisterTenantNotificationTestProbeRequest(
                "booking-created",
                ["in-app", "email"],
                "realtime",
                false,
                "clinic-admin.test-probe"),
            actorId: "admin-1",
            correlationId: "corr-notif-01",
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var dispatched = Assert.Single(dispatcher.Events);
        Assert.Equal(tenantId, dispatched.TenantId);
        Assert.Equal(ClinicRealtimeEventNames.NotificationCreated, dispatched.EventName);
        Assert.Equal("corr-notif-01", dispatched.CorrelationId);
    }

    [Fact]
    public async Task RegisterTestProbeAsync_InvalidRequest_DoesNotDispatchRealtimeEvent()
    {
        var repository = new InMemoryProbeNotificationRepository();
        var dispatcher = new RecordingRealtimeDispatcher();
        var handler = new TenantNotificationHandler(repository, dispatcher);

        var result = await handler.RegisterTestProbeAsync(
            Guid.NewGuid(),
            new RegisterTenantNotificationTestProbeRequest(
                "booking-created",
                ["in-app"],
                "realtime",
                false,
                "   "),
            actorId: "admin-1",
            correlationId: null,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Empty(dispatcher.Events);
    }

    [Fact]
    public async Task RegisterTestProbeAsync_WhenRealtimeGatewayTimesOut_StillPersistsProbeWithoutThrowing()
    {
        var repository = new InMemoryProbeNotificationRepository();
        var httpDispatcher = new HttpRealtimeEventDispatcher(
            new StubHttpClientFactory(new HttpClient(new DelayedHttpMessageHandler())
            {
                BaseAddress = new Uri("http://127.0.0.1:5035"),
                Timeout = TimeSpan.FromSeconds(2)
            }),
            Options.Create(new RealtimeDispatcherOptions
            {
                BaseUrl = "http://127.0.0.1:5035",
                InternalApiKey = "dev-key",
                Timeout = TimeSpan.FromMilliseconds(50)
            }),
            NullLogger<HttpRealtimeEventDispatcher>.Instance);

        var handler = new TenantNotificationHandler(repository, httpDispatcher);
        var tenantId = Guid.NewGuid();

        var result = await handler.RegisterTestProbeAsync(
            tenantId,
            new RegisterTenantNotificationTestProbeRequest(
                "payment-received",
                ["in-app"],
                "realtime",
                false,
                "clinic-admin.test-probe"),
            actorId: "admin-1",
            correlationId: "corr-notif-timeout",
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Single(repository.SavedProbes);
    }

    private sealed class RecordingRealtimeDispatcher : IRealtimeEventDispatcher
    {
        public List<(Guid TenantId, string EventName, object? Payload, string? CorrelationId)> Events { get; } = [];

        public Task DispatchAsync(
            Guid tenantId,
            string eventName,
            object? payload = null,
            string? correlationId = null,
            CancellationToken cancellationToken = default)
        {
            Events.Add((tenantId, eventName, payload, correlationId));
            return Task.CompletedTask;
        }
    }

    private sealed class StubHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class DelayedHttpMessageHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK);
        }
    }

    private sealed class InMemoryProbeNotificationRepository : ITenantNotificationRepository
    {
        public List<TenantNotificationTestProbeResponse> SavedProbes { get; } = [];

        public Task<TenantNotificationInboxQueryResult> ListInboxAsync(Guid tenantId, string? type, bool unreadOnly, int limit, CancellationToken cancellationToken)
            => Task.FromResult(new TenantNotificationInboxQueryResult([], 0, 0));

        public Task<int> MarkReadAsync(Guid tenantId, IReadOnlyCollection<Guid>? notificationIds, DateTimeOffset readAtUtc, string auditReason, string? actorId, string? correlationId, CancellationToken cancellationToken)
            => Task.FromResult(0);

        public Task<TenantNotificationPreferencesQueryResult> ListPreferencesAsync(Guid tenantId, int limit, CancellationToken cancellationToken)
            => Task.FromResult(new TenantNotificationPreferencesQueryResult([], new TenantNotificationQuietHoursPreference(false, "22:00", "07:00"), "realtime"));

        public Task<int> UpsertPreferencesAsync(Guid tenantId, IReadOnlyList<TenantNotificationPreferenceItem> items, TenantNotificationQuietHoursPreference quietHours, string digestMode, DateTimeOffset updatedAtUtc, string auditReason, string? actorId, string? correlationId, CancellationToken cancellationToken)
            => Task.FromResult(items.Count);

        public Task<TenantNotificationTestProbeResponse> RegisterTestProbeAsync(Guid tenantId, TenantNotificationTestProbeResponse probe, string auditReason, string? actorId, string? correlationId, CancellationToken cancellationToken)
        {
            SavedProbes.Add(probe);
            return Task.FromResult(probe);
        }

        public Task<TenantNotificationTestProbeQueryResult> ListTestProbesAsync(Guid tenantId, int limit, CancellationToken cancellationToken)
            => Task.FromResult(new TenantNotificationTestProbeQueryResult(SavedProbes, SavedProbes.Count));

        public Task<TenantNotificationDeliveryOutboxQueryResult> ListDeliveryOutboxAsync(Guid tenantId, int limit, string? status, string? channel, string? digestMode, string? createdWindow, string? eventId, string? quietHoursState, string? sourceType, Guid? sourceId, string? deliveryCorrelationId, string? deliveryActorId, string? lastErrorState, string? claimState, string? completionState, string? providerReferenceState, string? retryState, string? cancelState, CancellationToken cancellationToken)
            => Task.FromResult(new TenantNotificationDeliveryOutboxQueryResult([], 0));

        public Task<TenantNotificationDeliveryOutboxSummaryResponse> GetDeliveryOutboxSummaryAsync(Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult(new TenantNotificationDeliveryOutboxSummaryResponse(tenantId, 0, 0, 0, 0, 0, 0, null, null, "read-model"));

        public Task<TenantNotificationDeliveryOutboxItem?> GetDeliveryOutboxAsync(Guid tenantId, Guid outboxId, CancellationToken cancellationToken)
            => Task.FromResult<TenantNotificationDeliveryOutboxItem?>(null);

        public Task<TenantNotificationDeliveryOutboxDetailResponse?> GetDeliveryOutboxDetailAsync(Guid tenantId, Guid outboxId, CancellationToken cancellationToken)
            => Task.FromResult<TenantNotificationDeliveryOutboxDetailResponse?>(null);

        public Task<TenantNotificationDeliveryOutboxItem?> RetryDeliveryOutboxAsync(Guid tenantId, Guid outboxId, string requestedBy, string reason, CancellationToken cancellationToken)
            => Task.FromResult<TenantNotificationDeliveryOutboxItem?>(null);

        public Task<TenantNotificationDeliveryOutboxItem?> CancelDeliveryOutboxAsync(Guid tenantId, Guid outboxId, string requestedBy, string reason, CancellationToken cancellationToken)
            => Task.FromResult<TenantNotificationDeliveryOutboxItem?>(null);
    }
}
