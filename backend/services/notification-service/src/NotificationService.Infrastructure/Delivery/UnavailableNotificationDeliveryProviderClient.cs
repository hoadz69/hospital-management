using NotificationService.Application.Notifications;

namespace NotificationService.Infrastructure.Delivery;

/// <summary>
/// Provider placeholder an toàn cho đến khi Email/SMS/Zalo provider thật được cấu hình ở slice riêng.
/// </summary>
public sealed class UnavailableNotificationDeliveryProviderClient : INotificationDeliveryProviderClient
{
    /// <inheritdoc />
    public Task<NotificationDeliveryProviderResult> DeliverAsync(
        NotificationDeliveryWorkItem item,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(NotificationDeliveryProviderResult.Failure(
            "notification_delivery_provider.unconfigured",
            "Notification delivery provider is not configured."));
    }
}
