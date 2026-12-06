using ClinicSaaS.BuildingBlocks.Realtime;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Notifications;
using ClinicSaaS.Contracts.Realtime;

namespace NotificationService.Application.Notifications;

/// <summary>
/// Use case đọc notification inbox và cập nhật read-state cho một tenant.
/// </summary>
public sealed class TenantNotificationHandler
{
    private static readonly IReadOnlyDictionary<string, NotificationPreferenceTemplate> PreferenceTemplates =
        new Dictionary<string, NotificationPreferenceTemplate>(StringComparer.OrdinalIgnoreCase)
        {
            ["booking-created"] = new("booking-created", "Booking mới", "Lịch mới từ public booking hoặc nhân viên tạo"),
            ["booking-cancelled"] = new("booking-cancelled", "Booking hủy", "Bệnh nhân hoặc lễ tân hủy lịch"),
            ["payment-received"] = new("payment-received", "Payment received", "Thanh toán hóa đơn hoặc đặt cọc đã ghi nhận"),
            ["no-show"] = new("no-show", "No-show", "Lịch hẹn quá giờ nhưng bệnh nhân chưa tới"),
            ["reschedule"] = new("reschedule", "Reschedule", "Đổi bác sĩ, phòng hoặc khung giờ khám"),
            ["lab-result-ready"] = new("lab-result-ready", "Lab result ready", "Kết quả xét nghiệm sẵn sàng cho bác sĩ hoặc bệnh nhân"),
            ["system-alert"] = new("system-alert", "System alert", "Cảnh báo vận hành, tích hợp hoặc bảo mật")
        };

    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "booking",
        "payment",
        "alert"
    };

    private static readonly HashSet<string> AllowedPreferenceChannels = new(StringComparer.OrdinalIgnoreCase)
    {
        "in-app",
        "email",
        "sms",
        "zalo-oa"
    };

    private static readonly HashSet<string> AllowedDigestModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "realtime",
        "hourly",
        "daily-summary"
    };

    private static readonly HashSet<string> RetryableDeliveryOutboxStatuses = new(StringComparer.Ordinal)
    {
        "failed"
    };

    private static readonly HashSet<string> CancellableDeliveryOutboxStatuses = new(StringComparer.Ordinal)
    {
        "queued-provider-free",
        "failed"
    };
    private static readonly HashSet<string> DeliveryOutboxStatuses = new(StringComparer.Ordinal)
    {
        "queued-provider-free",
        "claimed",
        "failed",
        "sent",
        "cancelled"
    };

    private static readonly HashSet<string> DeliveryOutboxLastErrorStates = new(StringComparer.OrdinalIgnoreCase)
    {
        "present",
        "absent"
    };

    private static readonly HashSet<string> DeliveryOutboxClaimStates = new(StringComparer.OrdinalIgnoreCase)
    {
        "claimed",
        "unclaimed"
    };

    private static readonly HashSet<string> DeliveryOutboxCompletionStates = new(StringComparer.OrdinalIgnoreCase)
    {
        "completed",
        "open"
    };

    private static readonly HashSet<string> DeliveryOutboxProviderReferenceStates = new(StringComparer.OrdinalIgnoreCase)
    {
        "present",
        "absent"
    };

    private static readonly HashSet<string> DeliveryOutboxRetryStates = new(StringComparer.OrdinalIgnoreCase)
    {
        "present",
        "absent"
    };

    private static readonly HashSet<string> DeliveryOutboxCancelStates = new(StringComparer.OrdinalIgnoreCase)
    {
        "present",
        "absent"
    };

    private readonly ITenantNotificationRepository _repository;
    private readonly IRealtimeEventDispatcher _realtimeDispatcher;

    /// <summary>
    /// Tạo handler với repository notification tenant-scoped và dispatcher realtime tùy chọn.
    /// </summary>
    /// <param name="repository">Repository persistence cho notification inbox.</param>
    /// <param name="realtimeDispatcher">Dispatcher gửi sự kiện realtime sang Realtime Gateway (mặc định no-op nếu null).</param>
    public TenantNotificationHandler(
        ITenantNotificationRepository repository,
        IRealtimeEventDispatcher? realtimeDispatcher = null)
    {
        _repository = repository;
        _realtimeDispatcher = realtimeDispatcher ?? NoOpRealtimeEventDispatcher.Instance;
    }

    /// <summary>
    /// Đọc notification inbox theo filter đã validate cho Clinic Admin.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc notification.</param>
    /// <param name="type">Nhóm notification tùy chọn.</param>
    /// <param name="unreadOnly">Cho biết chỉ đọc notification chưa đọc hay không.</param>
    /// <param name="limit">Số dòng tối đa client yêu cầu.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Kết quả inbox hoặc lỗi validation.</returns>
    public async Task<Result<TenantNotificationInboxResponse>> ListInboxAsync(
        Guid tenantId,
        string? type,
        bool unreadOnly,
        int limit,
        CancellationToken cancellationToken)
    {
        var normalizedType = NormalizeType(type);
        if (normalizedType == InvalidTypeSentinel)
        {
            return Result<TenantNotificationInboxResponse>.Failure(NotificationErrors.InvalidType);
        }

        var clampedLimit = Math.Clamp(limit, 1, 50);
        var queryResult = await _repository.ListInboxAsync(
            tenantId,
            normalizedType,
            unreadOnly,
            clampedLimit,
            cancellationToken);

        return Result<TenantNotificationInboxResponse>.Success(new TenantNotificationInboxResponse(
            queryResult.Items,
            queryResult.Total,
            queryResult.Unread));
    }

    /// <summary>
    /// Đánh dấu notification đã đọc và ghi audit reason cho tenant hiện tại.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu notification.</param>
    /// <param name="request">Request mark-read từ API layer.</param>
    /// <param name="actorId">Actor thao tác nếu lấy được từ user context.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Response số dòng được mark-read hoặc lỗi validation.</returns>
    public async Task<Result<MarkTenantNotificationsReadResponse>> MarkReadAsync(
        Guid tenantId,
        MarkTenantNotificationsReadRequest request,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.AuditReason))
        {
            return Result<MarkTenantNotificationsReadResponse>.Failure(NotificationErrors.AuditReasonRequired);
        }

        var notificationIds = NormalizeNotificationIds(request.NotificationIds);
        if (notificationIds is { Count: > 100 })
        {
            return Result<MarkTenantNotificationsReadResponse>.Failure(NotificationErrors.TooManyIds);
        }

        var readAtUtc = DateTimeOffset.UtcNow;
        var markedRead = await _repository.MarkReadAsync(
            tenantId,
            notificationIds,
            readAtUtc,
            request.AuditReason.Trim(),
            actorId,
            correlationId,
            cancellationToken);

        return Result<MarkTenantNotificationsReadResponse>.Success(
            new MarkTenantNotificationsReadResponse(markedRead, readAtUtc));
    }

    /// <summary>
    /// Đọc cấu hình notification preference tenant-scoped đã lưu trong Notification Service.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc preference.</param>
    /// <param name="limit">Số dòng tối đa client yêu cầu.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Kết quả preference hoặc lỗi validation.</returns>
    public async Task<Result<TenantNotificationPreferencesResponse>> ListPreferencesAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken)
    {
        var clampedLimit = Math.Clamp(limit, 1, 50);
        var queryResult = await _repository.ListPreferencesAsync(tenantId, clampedLimit, cancellationToken);

        return Result<TenantNotificationPreferencesResponse>.Success(
            new TenantNotificationPreferencesResponse(
                queryResult.Items,
                queryResult.QuietHours,
                queryResult.DigestMode,
                "read-model"));
    }

    /// <summary>
    /// Lưu preference notification và ghi audit cấu hình cho tenant hiện tại.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu preference.</param>
    /// <param name="request">Request cập nhật preference từ API layer.</param>
    /// <param name="actorId">Actor thao tác nếu lấy được từ user context.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Response số dòng được cập nhật hoặc lỗi validation.</returns>
    public async Task<Result<UpdateTenantNotificationPreferencesResponse>> UpdatePreferencesAsync(
        Guid tenantId,
        UpdateTenantNotificationPreferencesRequest request,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.AuditReason))
        {
            return Result<UpdateTenantNotificationPreferencesResponse>.Failure(NotificationErrors.AuditReasonRequired);
        }

        var digestMode = NormalizeDigestMode(request.DigestMode);
        if (digestMode is null)
        {
            return Result<UpdateTenantNotificationPreferencesResponse>.Failure(NotificationErrors.InvalidDigestMode);
        }

        if (request.QuietHours is null
            || !IsValidClock(request.QuietHours.Start)
            || !IsValidClock(request.QuietHours.End))
        {
            return Result<UpdateTenantNotificationPreferencesResponse>.Failure(NotificationErrors.InvalidQuietHours);
        }

        var normalizedItems = NormalizePreferenceItems(request.Items);
        if (normalizedItems is null)
        {
            return Result<UpdateTenantNotificationPreferencesResponse>.Failure(NotificationErrors.InvalidPreference);
        }

        var updatedAtUtc = DateTimeOffset.UtcNow;
        var updated = await _repository.UpsertPreferencesAsync(
            tenantId,
            normalizedItems,
            request.QuietHours,
            digestMode,
            updatedAtUtc,
            request.AuditReason.Trim(),
            actorId,
            correlationId,
            cancellationToken);

        return Result<UpdateTenantNotificationPreferencesResponse>.Success(
            new UpdateTenantNotificationPreferencesResponse(updated, updatedAtUtc));
    }

    /// <summary>
    /// Ghi nhận test notification probe provider-free để worker/provider slice xử lý sau.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu probe.</param>
    /// <param name="request">Request test notification từ API layer.</param>
    /// <param name="actorId">Actor thao tác nếu lấy được từ user context.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Probe đã ghi nhận hoặc lỗi validation.</returns>
    public async Task<Result<TenantNotificationTestProbeResponse>> RegisterTestProbeAsync(
        Guid tenantId,
        RegisterTenantNotificationTestProbeRequest request,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.AuditReason))
        {
            return Result<TenantNotificationTestProbeResponse>.Failure(NotificationErrors.AuditReasonRequired);
        }

        if (string.IsNullOrWhiteSpace(request.EventId)
            || !PreferenceTemplates.TryGetValue(request.EventId.Trim(), out var template))
        {
            return Result<TenantNotificationTestProbeResponse>.Failure(NotificationErrors.InvalidPreference);
        }

        var digestMode = NormalizeDigestMode(request.DigestMode);
        if (digestMode is null)
        {
            return Result<TenantNotificationTestProbeResponse>.Failure(NotificationErrors.InvalidDigestMode);
        }

        var channels = NormalizeChannels(request.Channels);
        if (channels is null || channels.Count == 0)
        {
            return Result<TenantNotificationTestProbeResponse>.Failure(NotificationErrors.InvalidPreference);
        }

        var createdAtUtc = DateTimeOffset.UtcNow;
        var probe = new TenantNotificationTestProbeResponse(
            Guid.NewGuid(),
            tenantId,
            template.EventId,
            template.EventLabel,
            channels,
            digestMode,
            request.QuietHoursEnabled,
            "queued-provider-free",
            createdAtUtc,
            "read-model");

        var saved = await _repository.RegisterTestProbeAsync(
            tenantId,
            probe,
            request.AuditReason.Trim(),
            actorId,
            correlationId,
            cancellationToken);

        await _realtimeDispatcher.DispatchAsync(
            tenantId,
            ClinicRealtimeEventNames.NotificationCreated,
            new
            {
                notificationId = saved.Id,
                eventId = saved.EventId,
                eventLabel = saved.EventLabel,
                channels = saved.Channels,
                digestMode = saved.DigestMode,
                status = saved.Status,
                createdAtUtc = saved.CreatedAtUtc
            },
            correlationId,
            cancellationToken);

        return Result<TenantNotificationTestProbeResponse>.Success(saved);
    }

    /// <summary>
    /// Đọc lịch sử test notification probe provider-free gần nhất của tenant.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc probe history.</param>
    /// <param name="limit">Số dòng tối đa client yêu cầu.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Kết quả danh sách probe đã tenant-scope.</returns>
    public async Task<Result<TenantNotificationTestProbeListResponse>> ListTestProbesAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken)
    {
        var clampedLimit = Math.Clamp(limit, 1, 25);
        var queryResult = await _repository.ListTestProbesAsync(tenantId, clampedLimit, cancellationToken);

        return Result<TenantNotificationTestProbeListResponse>.Success(
            new TenantNotificationTestProbeListResponse(queryResult.Items, queryResult.Total));
    }

    /// <summary>
    /// Đọc delivery outbox provider-free gần nhất để Clinic Admin thấy provider queue chưa xử lý.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc delivery outbox.</param>
    /// <param name="limit">Số dòng tối đa client yêu cầu.</param>
    /// <param name="status">Trạng thái provider queue tùy chọn, null để đọc tất cả.</param>
    /// <param name="channel">Channel delivery tùy chọn, null để đọc tất cả.</param>
    /// <param name="digestMode">Digest mode tùy chọn, null để đọc tất cả.</param>
    /// <param name="createdWindow">Khoảng thời gian queue tùy chọn, null để đọc tất cả.</param>
    /// <param name="eventId">Mã sự kiện notification tùy chọn, null để đọc tất cả.</param>
    /// <param name="quietHoursState">Trạng thái quiet-hours tại thời điểm queue, null để đọc tất cả.</param>
    /// <param name="sourceType">Loại nguồn tạo delivery intent tùy chọn, null để đọc tất cả.</param>
    /// <param name="sourceId">ID nguồn tạo delivery intent tùy chọn, null để đọc tất cả.</param>
    /// <param name="deliveryCorrelationId">Correlation id đã ghi trên delivery intent tùy chọn, null để đọc tất cả.</param>
    /// <param name="deliveryActorId">Actor id đã ghi trên delivery intent tùy chọn, null để đọc tất cả.</param>
    /// <param name="lastErrorState">Trạng thái lỗi provider cuối cùng tùy chọn, null để đọc tất cả.</param>
    /// <param name="claimState">Trạng thái claim worker tùy chọn, null để đọc tất cả.</param>
    /// <param name="completionState">Trạng thái hoàn tất worker tùy chọn, null để đọc tất cả.</param>
    /// <param name="providerReferenceState">Trạng thái provider reference trong payload tùy chọn, null để đọc tất cả.</param>
    /// <param name="retryState">Trạng thái retry audit trong payload tùy chọn, null để đọc tất cả.</param>
    /// <param name="cancelState">Trạng thái cancel audit trong payload tùy chọn, null để đọc tất cả.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Kết quả danh sách delivery intent đã tenant-scope.</returns>
    public async Task<Result<TenantNotificationDeliveryOutboxListResponse>> ListDeliveryOutboxAsync(
        Guid tenantId,
        int limit,
        string? status,
        string? channel,
        string? digestMode,
        string? createdWindow,
        string? eventId,
        string? quietHoursState,
        string? sourceType,
        string? sourceId,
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
        if (!string.IsNullOrWhiteSpace(status) && !DeliveryOutboxStatuses.Contains(status))
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["status"] = [$"Notification delivery outbox status '{status}' is not supported."]
                }));
        }

        var normalizedChannel = NormalizeDeliveryOutboxChannel(channel);
        if (normalizedChannel == InvalidTypeSentinel)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["channel"] = [$"Notification delivery outbox channel '{channel}' is not supported."]
                }));
        }

        var normalizedDigestMode = NormalizeDigestMode(digestMode);
        if (!string.IsNullOrWhiteSpace(digestMode) && normalizedDigestMode is null)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["digestMode"] = [$"Notification delivery outbox digest mode '{digestMode}' is not supported."]
                }));
        }

        var normalizedCreatedWindow = NormalizeDeliveryOutboxCreatedWindow(createdWindow);
        if (normalizedCreatedWindow == InvalidTypeSentinel)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["createdWindow"] = [$"Notification delivery outbox created window '{createdWindow}' is not supported."]
                }));
        }

        var normalizedEventId = NormalizeDeliveryOutboxEventId(eventId);
        if (normalizedEventId == InvalidTypeSentinel)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["eventId"] = [$"Notification delivery outbox event id '{eventId}' is not supported."]
                }));
        }

        var normalizedQuietHoursState = NormalizeDeliveryOutboxQuietHoursState(quietHoursState);
        if (normalizedQuietHoursState == InvalidTypeSentinel)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["quietHoursState"] = [$"Notification delivery outbox quiet-hours state '{quietHoursState}' is not supported."]
                }));
        }

        var normalizedSourceType = NormalizeDeliveryOutboxSourceType(sourceType);
        if (normalizedSourceType == InvalidTypeSentinel)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["sourceType"] = [$"Notification delivery outbox source type '{sourceType}' is not supported."]
                }));
        }

        var normalizedSourceId = NormalizeDeliveryOutboxSourceId(sourceId);
        if (normalizedSourceId == Guid.Empty)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["sourceId"] = [$"Notification delivery outbox source id '{sourceId}' must be a valid UUID."]
                }));
        }

        var normalizedDeliveryCorrelationId = NormalizeDeliveryCorrelationId(deliveryCorrelationId);
        if (normalizedDeliveryCorrelationId == InvalidTypeSentinel)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["deliveryCorrelationId"] = ["Notification delivery outbox correlation id must be 128 characters or fewer."]
                }));
        }

        var normalizedDeliveryActorId = NormalizeDeliveryActorId(deliveryActorId);
        if (normalizedDeliveryActorId == InvalidTypeSentinel)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["deliveryActorId"] = ["Notification delivery outbox actor id must be 128 characters or fewer."]
                }));
        }

        var normalizedLastErrorState = NormalizeDeliveryOutboxLastErrorState(lastErrorState);
        if (normalizedLastErrorState == InvalidTypeSentinel)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["lastErrorState"] = [$"Notification delivery outbox last-error state '{lastErrorState}' is not supported."]
                }));
        }

        var normalizedClaimState = NormalizeDeliveryOutboxClaimState(claimState);
        if (normalizedClaimState == InvalidTypeSentinel)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["claimState"] = [$"Notification delivery outbox claim state '{claimState}' is not supported."]
                }));
        }

        var normalizedCompletionState = NormalizeDeliveryOutboxCompletionState(completionState);
        if (normalizedCompletionState == InvalidTypeSentinel)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["completionState"] = [$"Notification delivery outbox completion state '{completionState}' is not supported."]
                }));
        }

        var normalizedProviderReferenceState = NormalizeDeliveryOutboxProviderReferenceState(providerReferenceState);
        if (normalizedProviderReferenceState == InvalidTypeSentinel)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["providerReferenceState"] = [$"Notification delivery outbox provider reference state '{providerReferenceState}' is not supported."]
                }));
        }

        var normalizedRetryState = NormalizeDeliveryOutboxRetryState(retryState);
        if (normalizedRetryState == InvalidTypeSentinel)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["retryState"] = [$"Notification delivery outbox retry state '{retryState}' is not supported."]
                }));
        }

        var normalizedCancelState = NormalizeDeliveryOutboxCancelState(cancelState);
        if (normalizedCancelState == InvalidTypeSentinel)
        {
            return Result<TenantNotificationDeliveryOutboxListResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["cancelState"] = [$"Notification delivery outbox cancel state '{cancelState}' is not supported."]
                }));
        }

        var clampedLimit = Math.Clamp(limit, 1, 25);
        var queryResult = await _repository.ListDeliveryOutboxAsync(
            tenantId,
            clampedLimit,
            status,
            normalizedChannel,
            normalizedDigestMode,
            normalizedCreatedWindow,
            normalizedEventId,
            normalizedQuietHoursState,
            normalizedSourceType,
            normalizedSourceId,
            normalizedDeliveryCorrelationId,
            normalizedDeliveryActorId,
            normalizedLastErrorState,
            normalizedClaimState,
            normalizedCompletionState,
            normalizedProviderReferenceState,
            normalizedRetryState,
            normalizedCancelState,
            cancellationToken);

        return Result<TenantNotificationDeliveryOutboxListResponse>.Success(
            new TenantNotificationDeliveryOutboxListResponse(queryResult.Items, queryResult.Total));
    }

    /// <summary>
    /// Đọc summary delivery outbox provider-free để Clinic Admin theo dõi backlog worker.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc summary delivery outbox.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Summary trạng thái delivery outbox đã tenant-scope.</returns>
    public async Task<Result<TenantNotificationDeliveryOutboxSummaryResponse>> GetDeliveryOutboxSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return Result<TenantNotificationDeliveryOutboxSummaryResponse>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["tenantId"] = ["Tenant id must be a non-empty GUID."]
                }));
        }

        var summary = await _repository.GetDeliveryOutboxSummaryAsync(tenantId, cancellationToken);
        return Result<TenantNotificationDeliveryOutboxSummaryResponse>.Success(summary);
    }

    /// <summary>
    /// Đọc chi tiết delivery outbox provider-free để Clinic Admin kiểm tra payload an toàn.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu delivery outbox.</param>
    /// <param name="outboxId">ID delivery outbox cần đọc.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Chi tiết delivery outbox hoặc lỗi validation/not-found.</returns>
    public async Task<Result<TenantNotificationDeliveryOutboxDetailResponse>> GetDeliveryOutboxDetailAsync(
        Guid tenantId,
        Guid outboxId,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            validationErrors["tenantId"] = ["Tenant id must be a non-empty GUID."];
        }

        if (outboxId == Guid.Empty)
        {
            validationErrors["outboxId"] = ["Notification delivery outbox id must be a non-empty GUID."];
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantNotificationDeliveryOutboxDetailResponse>.Failure(NotificationErrors.Validation(validationErrors));
        }

        var detail = await _repository.GetDeliveryOutboxDetailAsync(tenantId, outboxId, cancellationToken);
        return detail is null
            ? Result<TenantNotificationDeliveryOutboxDetailResponse>.Failure(NotificationErrors.NotFound)
            : Result<TenantNotificationDeliveryOutboxDetailResponse>.Success(detail);
    }

    /// <summary>
    /// Đưa một delivery outbox provider-free bị lỗi về queue để worker/provider sau này thử lại.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu delivery outbox.</param>
    /// <param name="outboxId">ID delivery outbox cần retry.</param>
    /// <param name="request">Request retry từ API layer.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Delivery outbox sau khi retry hoặc lỗi validation/not-found.</returns>
    public async Task<Result<TenantNotificationDeliveryOutboxItem>> RetryDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        RetryTenantNotificationDeliveryOutboxRequest request,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            validationErrors["tenantId"] = ["Tenant id must be a non-empty GUID."];
        }

        if (outboxId == Guid.Empty)
        {
            validationErrors["outboxId"] = ["Notification delivery outbox id must be a non-empty GUID."];
        }

        if (request is null)
        {
            validationErrors["request"] = ["Notification delivery outbox retry request is required."];
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                validationErrors["reason"] = ["Reason is required for notification delivery outbox retry."];
            }

            if (string.IsNullOrWhiteSpace(request.RequestedBy))
            {
                validationErrors["requestedBy"] = ["RequestedBy is required for notification delivery outbox retry."];
            }
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantNotificationDeliveryOutboxItem>.Failure(NotificationErrors.Validation(validationErrors));
        }

        var current = await _repository.GetDeliveryOutboxAsync(tenantId, outboxId, cancellationToken);
        if (current is null)
        {
            return Result<TenantNotificationDeliveryOutboxItem>.Failure(NotificationErrors.NotFound);
        }

        if (!RetryableDeliveryOutboxStatuses.Contains(current.Status))
        {
            return Result<TenantNotificationDeliveryOutboxItem>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["status"] = [$"Notification delivery outbox status '{current.Status}' cannot be retried."]
                }));
        }

        var retried = await _repository.RetryDeliveryOutboxAsync(
            tenantId,
            outboxId,
            request!.RequestedBy.Trim(),
            request.Reason.Trim(),
            cancellationToken);
        return retried is null
            ? Result<TenantNotificationDeliveryOutboxItem>.Failure(NotificationErrors.NotFound)
            : Result<TenantNotificationDeliveryOutboxItem>.Success(retried);
    }

    /// <summary>
    /// Hủy một delivery outbox provider-free trước khi worker/provider thật xử lý.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu delivery outbox.</param>
    /// <param name="outboxId">ID delivery outbox cần hủy.</param>
    /// <param name="request">Request hủy từ API layer.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Delivery outbox sau khi hủy hoặc lỗi validation/not-found.</returns>
    public async Task<Result<TenantNotificationDeliveryOutboxItem>> CancelDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        CancelTenantNotificationDeliveryOutboxRequest request,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            validationErrors["tenantId"] = ["Tenant id must be a non-empty GUID."];
        }

        if (outboxId == Guid.Empty)
        {
            validationErrors["outboxId"] = ["Notification delivery outbox id must be a non-empty GUID."];
        }

        if (request is null)
        {
            validationErrors["request"] = ["Notification delivery outbox cancel request is required."];
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                validationErrors["reason"] = ["Reason is required for notification delivery outbox cancel."];
            }

            if (string.IsNullOrWhiteSpace(request.RequestedBy))
            {
                validationErrors["requestedBy"] = ["RequestedBy is required for notification delivery outbox cancel."];
            }
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantNotificationDeliveryOutboxItem>.Failure(NotificationErrors.Validation(validationErrors));
        }

        var current = await _repository.GetDeliveryOutboxAsync(tenantId, outboxId, cancellationToken);
        if (current is null)
        {
            return Result<TenantNotificationDeliveryOutboxItem>.Failure(NotificationErrors.NotFound);
        }

        if (!CancellableDeliveryOutboxStatuses.Contains(current.Status))
        {
            return Result<TenantNotificationDeliveryOutboxItem>.Failure(NotificationErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["status"] = [$"Notification delivery outbox status '{current.Status}' cannot be cancelled."]
                }));
        }

        var cancelled = await _repository.CancelDeliveryOutboxAsync(
            tenantId,
            outboxId,
            request!.RequestedBy.Trim(),
            request.Reason.Trim(),
            cancellationToken);
        return cancelled is null
            ? Result<TenantNotificationDeliveryOutboxItem>.Failure(NotificationErrors.NotFound)
            : Result<TenantNotificationDeliveryOutboxItem>.Success(cancelled);
    }

    private const string InvalidTypeSentinel = "__invalid_notification_type__";

    private static string? NormalizeType(string? type)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            return null;
        }

        var normalized = type.Trim().ToLowerInvariant();
        return AllowedTypes.Contains(normalized) ? normalized : InvalidTypeSentinel;
    }

    private static string? NormalizeDeliveryOutboxChannel(string? channel)
    {
        if (string.IsNullOrWhiteSpace(channel))
        {
            return null;
        }

        var normalized = channel.Trim().ToLowerInvariant();
        return AllowedPreferenceChannels.Contains(normalized) ? normalized : InvalidTypeSentinel;
    }

    private static IReadOnlyCollection<Guid>? NormalizeNotificationIds(IReadOnlyList<Guid>? notificationIds)
    {
        if (notificationIds is null || notificationIds.Count == 0)
        {
            return null;
        }

        return notificationIds.Where(id => id != Guid.Empty).Distinct().ToArray();
    }

    private static string? NormalizeDigestMode(string? digestMode)
    {
        if (string.IsNullOrWhiteSpace(digestMode))
        {
            return null;
        }

        var normalized = digestMode.Trim().ToLowerInvariant();
        return AllowedDigestModes.Contains(normalized) ? normalized : null;
    }

    private static string? NormalizeDeliveryOutboxCreatedWindow(string? createdWindow)
    {
        if (string.IsNullOrWhiteSpace(createdWindow))
        {
            return null;
        }

        var normalized = createdWindow.Trim().ToLowerInvariant();
        return normalized is "last-30-days" or "days-31-90" or "older-than-90-days"
            ? normalized
            : InvalidTypeSentinel;
    }

    private static string? NormalizeDeliveryOutboxEventId(string? eventId)
    {
        if (string.IsNullOrWhiteSpace(eventId))
        {
            return null;
        }

        var normalized = eventId.Trim().ToLowerInvariant();
        return PreferenceTemplates.ContainsKey(normalized) ? normalized : InvalidTypeSentinel;
    }

    private static string? NormalizeDeliveryOutboxQuietHoursState(string? quietHoursState)
    {
        if (string.IsNullOrWhiteSpace(quietHoursState))
        {
            return null;
        }

        var normalized = quietHoursState.Trim().ToLowerInvariant();
        return normalized is "enabled" or "disabled" ? normalized : InvalidTypeSentinel;
    }

    private static string? NormalizeDeliveryOutboxSourceType(string? sourceType)
    {
        if (string.IsNullOrWhiteSpace(sourceType))
        {
            return null;
        }

        var normalized = sourceType.Trim().ToLowerInvariant();
        return normalized == "test-probe" ? normalized : InvalidTypeSentinel;
    }

    private static Guid? NormalizeDeliveryOutboxSourceId(string? sourceId)
    {
        if (string.IsNullOrWhiteSpace(sourceId))
        {
            return null;
        }

        return Guid.TryParse(sourceId.Trim(), out var parsed) && parsed != Guid.Empty
            ? parsed
            : Guid.Empty;
    }

    private static string? NormalizeDeliveryCorrelationId(string? correlationId)
    {
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            return null;
        }

        var normalized = correlationId.Trim();
        return normalized.Length <= 128 ? normalized : InvalidTypeSentinel;
    }

    private static string? NormalizeDeliveryActorId(string? actorId)
    {
        if (string.IsNullOrWhiteSpace(actorId))
        {
            return null;
        }

        var normalized = actorId.Trim();
        return normalized.Length <= 128 ? normalized : InvalidTypeSentinel;
    }

    private static string? NormalizeDeliveryOutboxLastErrorState(string? state)
    {
        if (string.IsNullOrWhiteSpace(state))
        {
            return null;
        }

        var normalized = state.Trim();
        return DeliveryOutboxLastErrorStates.Contains(normalized)
            ? normalized.ToLowerInvariant()
            : InvalidTypeSentinel;
    }

    private static string? NormalizeDeliveryOutboxClaimState(string? state)
    {
        if (string.IsNullOrWhiteSpace(state))
        {
            return null;
        }

        var normalized = state.Trim();
        return DeliveryOutboxClaimStates.Contains(normalized)
            ? normalized.ToLowerInvariant()
            : InvalidTypeSentinel;
    }

    private static string? NormalizeDeliveryOutboxCompletionState(string? state)
    {
        if (string.IsNullOrWhiteSpace(state))
        {
            return null;
        }

        var normalized = state.Trim();
        return DeliveryOutboxCompletionStates.Contains(normalized)
            ? normalized.ToLowerInvariant()
            : InvalidTypeSentinel;
    }

    private static string? NormalizeDeliveryOutboxProviderReferenceState(string? state)
    {
        if (string.IsNullOrWhiteSpace(state))
        {
            return null;
        }

        var normalized = state.Trim();
        return DeliveryOutboxProviderReferenceStates.Contains(normalized)
            ? normalized.ToLowerInvariant()
            : InvalidTypeSentinel;
    }

    private static string? NormalizeDeliveryOutboxRetryState(string? state)
    {
        if (string.IsNullOrWhiteSpace(state))
        {
            return null;
        }

        var normalized = state.Trim();
        return DeliveryOutboxRetryStates.Contains(normalized)
            ? normalized.ToLowerInvariant()
            : InvalidTypeSentinel;
    }

    private static string? NormalizeDeliveryOutboxCancelState(string? state)
    {
        if (string.IsNullOrWhiteSpace(state))
        {
            return null;
        }

        var normalized = state.Trim();
        return DeliveryOutboxCancelStates.Contains(normalized)
            ? normalized.ToLowerInvariant()
            : InvalidTypeSentinel;
    }

    private static bool IsValidClock(string? value)
    {
        return TimeOnly.TryParseExact(value, "HH:mm", out _);
    }

    private static IReadOnlyList<TenantNotificationPreferenceItem>? NormalizePreferenceItems(
        IReadOnlyList<UpdateTenantNotificationPreferenceItem>? items)
    {
        if (items is null || items.Count == 0 || items.Count > PreferenceTemplates.Count)
        {
            return null;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalized = new List<TenantNotificationPreferenceItem>(items.Count);
        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item.EventId)
                || !PreferenceTemplates.TryGetValue(item.EventId.Trim(), out var template)
                || !seen.Add(template.EventId))
            {
                return null;
            }

            var channels = item.EnabledChannels?
                .Where(channel => !string.IsNullOrWhiteSpace(channel))
                .Select(channel => channel.Trim().ToLowerInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (channels is null || channels.Any(channel => !AllowedPreferenceChannels.Contains(channel)))
            {
                return null;
            }

            normalized.Add(new TenantNotificationPreferenceItem(
                template.EventId,
                template.EventLabel,
                template.EventDescription,
                channels));
        }

        return normalized;
    }

    private static IReadOnlyList<string>? NormalizeChannels(IReadOnlyList<string>? channels)
    {
        var normalized = channels?
            .Where(channel => !string.IsNullOrWhiteSpace(channel))
            .Select(channel => channel.Trim().ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (normalized is null || normalized.Any(channel => !AllowedPreferenceChannels.Contains(channel)))
        {
            return null;
        }

        return normalized;
    }

    private sealed record NotificationPreferenceTemplate(
        string EventId,
        string EventLabel,
        string EventDescription);
}

/// <summary>
/// Lỗi nghiệp vụ ổn định của Notification Service Application layer.
/// </summary>
public static class NotificationErrors
{
    /// <summary>
    /// Filter type notification không thuộc whitelist nghiệp vụ.
    /// </summary>
    public static Error InvalidType { get; } = new(
        "notifications.invalid_type",
        "Notification type must be booking, payment, or alert.");

    /// <summary>
    /// Mark-read thiếu lý do audit bắt buộc.
    /// </summary>
    public static Error AuditReasonRequired { get; } = new(
        "notifications.audit_reason_required",
        "Audit reason is required when marking notifications as read.");

    /// <summary>
    /// Request mark-read chứa quá nhiều notification id cho một lần thao tác.
    /// </summary>
    public static Error TooManyIds { get; } = new(
        "notifications.too_many_ids",
        "A mark-read request can include at most 100 notification ids.");

    /// <summary>
    /// Preference request chứa event hoặc channel ngoài whitelist.
    /// </summary>
    public static Error InvalidPreference { get; } = new(
        "notifications.invalid_preference",
        "Notification preference contains an unsupported event or channel.");

    /// <summary>
    /// Digest mode không thuộc các cadence đang hỗ trợ.
    /// </summary>
    public static Error InvalidDigestMode { get; } = new(
        "notifications.invalid_digest_mode",
        "Digest mode must be realtime, hourly, or daily-summary.");

    /// <summary>
    /// Quiet hours không dùng định dạng HH:mm hợp lệ.
    /// </summary>
    public static Error InvalidQuietHours { get; } = new(
        "notifications.invalid_quiet_hours",
        "Quiet hours must use HH:mm values.");

    /// <summary>
    /// Delivery outbox không tồn tại trong tenant hiện tại.
    /// </summary>
    public static Error NotFound { get; } = new(
        "notifications.not_found",
        "Notification delivery outbox was not found for this tenant.");

    /// <summary>
    /// Tạo lỗi validation có chi tiết field cho Notification Service.
    /// </summary>
    /// <param name="details">Chi tiết lỗi theo từng field request.</param>
    /// <returns>Lỗi validation chuẩn của Notification Service.</returns>
    public static Error Validation(IReadOnlyDictionary<string, string[]> details) => new(
        "notifications.validation",
        "Notification request is invalid.",
        details);
}
