using ClinicSaaS.Contracts.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NotificationService.Application.Notifications;
using NotificationService.Infrastructure.Delivery;
using Xunit;

namespace NotificationService.Tests;

/// <summary>
/// Unit test cho NotificationService Application handler và cấu hình guard của delivery worker.
/// </summary>
public sealed class TenantNotificationHandlerTests
{
    /// <summary>
    /// Xác nhận GetDeliveryOutboxSummaryAsync chặn tenant rỗng và không gọi repository.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra kết quả validation.</returns>
    [Fact]
    public async Task GetDeliveryOutboxSummaryAsync_EmptyTenantId_ReturnsValidationError()
    {
        var repository = new RecordingNotificationRepository();
        var handler = new TenantNotificationHandler(repository);

        var result = await handler.GetDeliveryOutboxSummaryAsync(Guid.Empty, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("notifications.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains("tenantId", result.Error.Details!.Keys);
        Assert.Equal(0, repository.InvocationCount);
    }

    /// <summary>
    /// Xác nhận GetDeliveryOutboxDetailAsync chặn cả tenant rỗng và outboxId rỗng.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra danh sách field lỗi.</returns>
    [Fact]
    public async Task GetDeliveryOutboxDetailAsync_EmptyTenantIdAndOutboxId_ReturnsValidationError()
    {
        var repository = new RecordingNotificationRepository();
        var handler = new TenantNotificationHandler(repository);

        var result = await handler.GetDeliveryOutboxDetailAsync(Guid.Empty, Guid.Empty, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("notifications.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains("tenantId", result.Error.Details!.Keys);
        Assert.Contains("outboxId", result.Error.Details.Keys);
        Assert.Equal(0, repository.InvocationCount);
    }

    /// <summary>
    /// Xác nhận ListDeliveryOutboxAsync từ chối status ngoài whitelist của delivery outbox.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra lỗi validation của status.</returns>
    [Fact]
    public async Task ListDeliveryOutboxAsync_InvalidStatus_ReturnsValidationError()
    {
        var repository = new RecordingNotificationRepository();
        var handler = new TenantNotificationHandler(repository);

        var result = await handler.ListDeliveryOutboxAsync(
            Guid.NewGuid(),
            10,
            status: "unknown-status",
            channel: null,
            digestMode: null,
            createdWindow: null,
            eventId: null,
            quietHoursState: null,
            sourceType: null,
            sourceId: null,
            deliveryCorrelationId: null,
            deliveryActorId: null,
            lastErrorState: null,
            claimState: null,
            completionState: null,
            providerReferenceState: null,
            retryState: null,
            cancelState: null,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("notifications.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains("status", result.Error.Details!.Keys);
        Assert.Equal(0, repository.InvocationCount);
    }

    /// <summary>
    /// Xác nhận ListDeliveryOutboxAsync từ chối channel không nằm trong whitelist hỗ trợ.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra lỗi validation của channel.</returns>
    [Fact]
    public async Task ListDeliveryOutboxAsync_InvalidChannel_ReturnsValidationError()
    {
        var repository = new RecordingNotificationRepository();
        var handler = new TenantNotificationHandler(repository);

        var result = await handler.ListDeliveryOutboxAsync(
            Guid.NewGuid(),
            10,
            status: "failed",
            channel: "fax",
            digestMode: null,
            createdWindow: null,
            eventId: null,
            quietHoursState: null,
            sourceType: null,
            sourceId: null,
            deliveryCorrelationId: null,
            deliveryActorId: null,
            lastErrorState: null,
            claimState: null,
            completionState: null,
            providerReferenceState: null,
            retryState: null,
            cancelState: null,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("notifications.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains("channel", result.Error.Details!.Keys);
        Assert.Equal(0, repository.InvocationCount);
    }

    /// <summary>
    /// Xác nhận ListDeliveryOutboxAsync từ chối retryState không thuộc present/absent.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra lỗi validation của retryState.</returns>
    [Fact]
    public async Task ListDeliveryOutboxAsync_InvalidRetryState_ReturnsValidationError()
    {
        var repository = new RecordingNotificationRepository();
        var handler = new TenantNotificationHandler(repository);

        var result = await handler.ListDeliveryOutboxAsync(
            Guid.NewGuid(),
            10,
            status: null,
            channel: null,
            digestMode: null,
            createdWindow: null,
            eventId: null,
            quietHoursState: null,
            sourceType: null,
            sourceId: null,
            deliveryCorrelationId: null,
            deliveryActorId: null,
            lastErrorState: null,
            claimState: null,
            completionState: null,
            providerReferenceState: null,
            retryState: "sometimes",
            cancelState: null,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("notifications.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains("retryState", result.Error.Details!.Keys);
        Assert.Equal(0, repository.InvocationCount);
    }

    /// <summary>
    /// Xác nhận ListDeliveryOutboxAsync từ chối cancelState không thuộc present/absent.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra lỗi validation của cancelState.</returns>
    [Fact]
    public async Task ListDeliveryOutboxAsync_InvalidCancelState_ReturnsValidationError()
    {
        var repository = new RecordingNotificationRepository();
        var handler = new TenantNotificationHandler(repository);

        var result = await handler.ListDeliveryOutboxAsync(
            Guid.NewGuid(),
            10,
            status: null,
            channel: null,
            digestMode: null,
            createdWindow: null,
            eventId: null,
            quietHoursState: null,
            sourceType: null,
            sourceId: null,
            deliveryCorrelationId: null,
            deliveryActorId: null,
            lastErrorState: null,
            claimState: null,
            completionState: null,
            providerReferenceState: null,
            retryState: null,
            cancelState: "maybe",
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("notifications.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains("cancelState", result.Error.Details!.Keys);
        Assert.Equal(0, repository.InvocationCount);
    }

    /// <summary>
    /// Xác nhận ListDeliveryOutboxAsync chuẩn hóa filter hợp lệ và truyền đúng tenant scope xuống repository.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra tham số đã chuẩn hóa.</returns>
    [Fact]
    public async Task ListDeliveryOutboxAsync_ValidFilters_NormalizesAndForwardsToRepository()
    {
        var tenantId = Guid.NewGuid();
        var repository = new RecordingNotificationRepository();
        var handler = new TenantNotificationHandler(repository);

        var result = await handler.ListDeliveryOutboxAsync(
            tenantId,
            limit: 100,
            status: "failed",
            channel: " EMAIL ",
            digestMode: null,
            createdWindow: null,
            eventId: null,
            quietHoursState: null,
            sourceType: null,
            sourceId: null,
            deliveryCorrelationId: null,
            deliveryActorId: null,
            lastErrorState: null,
            claimState: null,
            completionState: null,
            providerReferenceState: null,
            retryState: "PRESENT",
            cancelState: "ABSENT",
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repository.InvocationCount);
        Assert.Equal(tenantId, repository.LastTenantId);
        Assert.Equal(25, repository.LastLimit);
        Assert.Equal("failed", repository.LastStatus);
        Assert.Equal("email", repository.LastChannel);
        Assert.Equal("present", repository.LastRetryState);
        Assert.Equal("absent", repository.LastCancelState);
    }

    /// <summary>
    /// Xác nhận NotificationDeliveryWorker tắt theo mặc định và từ chối cấu hình bật khi provider vẫn là Disabled.
    /// </summary>
    /// <returns>Task hoàn tất sau khi chạy guard mặc định của worker.</returns>
    [Fact]
    public async Task NotificationDeliveryWorker_DisabledByDefaultGuard_DoesNotPollWithoutExplicitProvider()
    {
        var defaultOptions = new NotificationDeliveryWorkerOptions();
        Assert.False(defaultOptions.Enabled);
        Assert.Equal(NotificationDeliveryWorkerOptions.DisabledProvider, defaultOptions.Provider);
        Assert.True(defaultOptions.HasValidProviderConfiguration());

        var enabledWithoutProvider = new NotificationDeliveryWorkerOptions
        {
            Enabled = true,
            Provider = NotificationDeliveryWorkerOptions.DisabledProvider
        };
        Assert.False(enabledWithoutProvider.HasValidProviderConfiguration());

        var scopeFactory = new RecordingScopeFactory();
        using var worker = new NotificationDeliveryWorker(
            scopeFactory,
            Options.Create(defaultOptions),
            NullLogger<NotificationDeliveryWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(0, scopeFactory.CreateScopeCount);
    }

    private sealed class RecordingScopeFactory : IServiceScopeFactory
    {
        public int CreateScopeCount { get; private set; }

        public IServiceScope CreateScope()
        {
            CreateScopeCount++;
            throw new InvalidOperationException("Worker disabled by default must not create DI scopes.");
        }
    }

    private sealed class RecordingNotificationRepository : ITenantNotificationRepository
    {
        public int InvocationCount { get; private set; }
        public Guid LastTenantId { get; private set; }
        public int LastLimit { get; private set; }
        public string? LastStatus { get; private set; }
        public string? LastChannel { get; private set; }
        public string? LastRetryState { get; private set; }
        public string? LastCancelState { get; private set; }

        public Task<TenantNotificationInboxQueryResult> ListInboxAsync(
            Guid tenantId,
            string? type,
            bool unreadOnly,
            int limit,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            return Task.FromResult(new TenantNotificationInboxQueryResult([], 0, 0));
        }

        public Task<int> MarkReadAsync(
            Guid tenantId,
            IReadOnlyCollection<Guid>? notificationIds,
            DateTimeOffset readAtUtc,
            string auditReason,
            string? actorId,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            return Task.FromResult(0);
        }

        public Task<TenantNotificationPreferencesQueryResult> ListPreferencesAsync(
            Guid tenantId,
            int limit,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            return Task.FromResult(new TenantNotificationPreferencesQueryResult(
                [],
                new TenantNotificationQuietHoursPreference(false, "22:00", "07:00"),
                "realtime"));
        }

        public Task<int> UpsertPreferencesAsync(
            Guid tenantId,
            IReadOnlyList<TenantNotificationPreferenceItem> items,
            TenantNotificationQuietHoursPreference quietHours,
            string digestMode,
            DateTimeOffset updatedAtUtc,
            string auditReason,
            string? actorId,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            return Task.FromResult(items.Count);
        }

        public Task<TenantNotificationTestProbeResponse> RegisterTestProbeAsync(
            Guid tenantId,
            TenantNotificationTestProbeResponse probe,
            string auditReason,
            string? actorId,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            return Task.FromResult(probe);
        }

        public Task<TenantNotificationTestProbeQueryResult> ListTestProbesAsync(
            Guid tenantId,
            int limit,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            return Task.FromResult(new TenantNotificationTestProbeQueryResult([], 0));
        }

        public Task<TenantNotificationDeliveryOutboxQueryResult> ListDeliveryOutboxAsync(
            Guid tenantId,
            int limit,
            string? status,
            string? channel,
            string? digestMode,
            string? createdWindow,
            string? eventId,
            string? quietHoursState,
            string? sourceType,
            Guid? sourceId,
            string? deliveryCorrelationId,
            string? deliveryActorId,
            string? lastErrorState,
            string? claimState,
            string? completionState,
            string? providerReferenceState,
            string? retryState,
            string? cancelState,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            LastLimit = limit;
            LastStatus = status;
            LastChannel = channel;
            LastRetryState = retryState;
            LastCancelState = cancelState;
            return Task.FromResult(new TenantNotificationDeliveryOutboxQueryResult([], 0));
        }

        public Task<TenantNotificationDeliveryOutboxSummaryResponse> GetDeliveryOutboxSummaryAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            return Task.FromResult(new TenantNotificationDeliveryOutboxSummaryResponse(
                tenantId, 0, 0, 0, 0, 0, 0, null, null, "read-model"));
        }

        public Task<TenantNotificationDeliveryOutboxItem?> GetDeliveryOutboxAsync(
            Guid tenantId,
            Guid outboxId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            return Task.FromResult<TenantNotificationDeliveryOutboxItem?>(null);
        }

        public Task<TenantNotificationDeliveryOutboxDetailResponse?> GetDeliveryOutboxDetailAsync(
            Guid tenantId,
            Guid outboxId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            return Task.FromResult<TenantNotificationDeliveryOutboxDetailResponse?>(null);
        }

        public Task<TenantNotificationDeliveryOutboxItem?> RetryDeliveryOutboxAsync(
            Guid tenantId,
            Guid outboxId,
            string requestedBy,
            string reason,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            return Task.FromResult<TenantNotificationDeliveryOutboxItem?>(null);
        }

        public Task<TenantNotificationDeliveryOutboxItem?> CancelDeliveryOutboxAsync(
            Guid tenantId,
            Guid outboxId,
            string requestedBy,
            string reason,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            return Task.FromResult<TenantNotificationDeliveryOutboxItem?>(null);
        }
    }
}
