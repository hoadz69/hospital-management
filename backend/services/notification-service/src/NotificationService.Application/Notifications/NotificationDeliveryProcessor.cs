namespace NotificationService.Application.Notifications;

/// <summary>
/// Application processor claim một notification delivery outbox và cập nhật trạng thái sau khi gọi provider.
/// </summary>
public class NotificationDeliveryProcessor
{
    private readonly INotificationDeliveryOutboxWorkerRepository _repository;
    private readonly INotificationDeliveryProviderClient _providerClient;

    /// <summary>
    /// Khởi tạo processor với repository outbox và notification provider port.
    /// </summary>
    /// <param name="repository">Repository claim/sent/failed delivery outbox.</param>
    /// <param name="providerClient">Port gửi notification qua provider đã được cấu hình bởi Infrastructure.</param>
    public NotificationDeliveryProcessor(
        INotificationDeliveryOutboxWorkerRepository repository,
        INotificationDeliveryProviderClient providerClient)
    {
        _repository = repository;
        _providerClient = providerClient;
    }

    /// <summary>
    /// Xử lý tối đa một delivery outbox đang queued hoặc claimed quá lease.
    /// </summary>
    /// <param name="processingLease">Thời gian lease tối đa trước khi outbox claimed được claim lại.</param>
    /// <param name="cancellationToken">Token hủy claim/provider/status update.</param>
    /// <returns>True nếu có outbox được claim và xử lý.</returns>
    public virtual async Task<bool> ProcessNextAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken)
    {
        var item = await _repository.ClaimNextAsync(processingLease, cancellationToken);
        if (item is null)
        {
            return false;
        }

        NotificationDeliveryProviderResult result;
        try
        {
            result = await _providerClient.DeliverAsync(item, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            result = NotificationDeliveryProviderResult.Failure(
                "notification_delivery_provider.exception",
                $"Notification delivery provider failed with {ex.GetType().Name}.");
        }

        if (result.IsSuccess)
        {
            await _repository.MarkSentAsync(
                item.OutboxId,
                NormalizeError(result.ProviderReference, "provider-accepted"),
                cancellationToken);
            return true;
        }

        await _repository.MarkFailedAsync(
            item.OutboxId,
            NormalizeError(result.ErrorCode, "notification_delivery_provider.failed"),
            NormalizeError(result.ErrorMessage, "Notification delivery provider failed."),
            cancellationToken);
        return true;
    }

    private static string NormalizeError(string? value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}
