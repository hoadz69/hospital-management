namespace NotificationService.Application.Notifications;

/// <summary>
/// Work item delivery outbox đã claim để worker notification provider xử lý ngoài request lifecycle.
/// </summary>
/// <param name="OutboxId">Định danh delivery outbox đang xử lý.</param>
/// <param name="TenantId">Tenant sở hữu delivery outbox.</param>
/// <param name="SourceType">Loại nguồn tạo delivery intent, hiện là test-probe.</param>
/// <param name="SourceId">Định danh nguồn tạo delivery intent.</param>
/// <param name="EventId">Mã sự kiện notification cần gửi.</param>
/// <param name="EventLabel">Nhãn sự kiện tại thời điểm queue.</param>
/// <param name="Channel">Channel cần gửi: in-app, email, sms hoặc zalo-oa.</param>
/// <param name="ProviderPayloadJson">Payload an toàn cho provider worker, không chứa secret.</param>
public sealed record NotificationDeliveryWorkItem(
    Guid OutboxId,
    Guid TenantId,
    string SourceType,
    Guid SourceId,
    string EventId,
    string EventLabel,
    string Channel,
    string ProviderPayloadJson);

/// <summary>
/// Kết quả gọi notification provider đã được làm sạch để ghi audit outbox.
/// </summary>
/// <param name="IsSuccess">Cho biết provider đã nhận delivery intent hay chưa.</param>
/// <param name="ProviderReference">Mã tham chiếu an toàn từ provider nếu có.</param>
/// <param name="ErrorCode">Mã lỗi an toàn khi provider/client thất bại.</param>
/// <param name="ErrorMessage">Thông điệp lỗi an toàn, không chứa secret/raw provider payload.</param>
public sealed record NotificationDeliveryProviderResult(
    bool IsSuccess,
    string? ProviderReference,
    string? ErrorCode,
    string? ErrorMessage)
{
    /// <summary>
    /// Tạo kết quả gửi notification thành công.
    /// </summary>
    /// <param name="providerReference">Mã tham chiếu provider an toàn cho vận hành đối chiếu.</param>
    /// <returns>Kết quả success cho processor.</returns>
    public static NotificationDeliveryProviderResult Success(string providerReference)
    {
        return new NotificationDeliveryProviderResult(true, providerReference, null, null);
    }

    /// <summary>
    /// Tạo kết quả gửi notification thất bại với lỗi an toàn.
    /// </summary>
    /// <param name="errorCode">Mã lỗi ngắn, không chứa dữ liệu nhạy cảm.</param>
    /// <param name="errorMessage">Thông điệp lỗi an toàn cho operator.</param>
    /// <returns>Kết quả failure cho processor.</returns>
    public static NotificationDeliveryProviderResult Failure(string errorCode, string errorMessage)
    {
        return new NotificationDeliveryProviderResult(false, null, errorCode, errorMessage);
    }
}

/// <summary>
/// Port persistence riêng cho worker claim và cập nhật notification delivery outbox.
/// </summary>
public interface INotificationDeliveryOutboxWorkerRepository
{
    /// <summary>
    /// Claim tối đa một delivery outbox đang queued hoặc claimed quá lease.
    /// </summary>
    /// <param name="processingLease">Thời gian lease tối đa trước khi outbox claimed được claim lại.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Work item cần xử lý, hoặc null nếu chưa có outbox phù hợp.</returns>
    Task<NotificationDeliveryWorkItem?> ClaimNextAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đánh dấu delivery outbox đã gửi thành công.
    /// </summary>
    /// <param name="outboxId">Outbox đã được provider xử lý thành công.</param>
    /// <param name="providerReference">Mã tham chiếu provider an toàn để lưu audit.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    Task MarkSentAsync(
        Guid outboxId,
        string providerReference,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đánh dấu delivery outbox thất bại với lỗi đã làm sạch.
    /// </summary>
    /// <param name="outboxId">Outbox đang claimed nhưng provider/client thất bại.</param>
    /// <param name="errorCode">Mã lỗi an toàn.</param>
    /// <param name="errorMessage">Thông điệp lỗi an toàn.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    Task MarkFailedAsync(
        Guid outboxId,
        string errorCode,
        string errorMessage,
        CancellationToken cancellationToken);
}

/// <summary>
/// Port gọi notification provider theo channel sau khi outbox đã claim.
/// </summary>
public interface INotificationDeliveryProviderClient
{
    /// <summary>
    /// Gửi delivery intent tới provider phù hợp với channel của work item.
    /// </summary>
    /// <param name="item">Delivery outbox đã claim, gồm payload đã làm sạch.</param>
    /// <param name="cancellationToken">Token hủy thao tác provider.</param>
    /// <returns>Kết quả provider đã được làm sạch để ghi audit.</returns>
    Task<NotificationDeliveryProviderResult> DeliverAsync(
        NotificationDeliveryWorkItem item,
        CancellationToken cancellationToken);
}
