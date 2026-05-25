namespace ApiGateway.Application.Notifications;

/// <summary>
/// HTTP client port để API Gateway forward notification tenant routes sang Notification Service.
/// </summary>
public interface INotificationServiceClient
{
    /// <summary>
    /// Forward GET danh sách notification inbox của một tenant.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc notification.</param>
    /// <param name="type">Nhóm notification cần lọc, hoặc null.</param>
    /// <param name="unreadOnly">Cho biết chỉ lấy notification chưa đọc hay không.</param>
    /// <param name="limit">Số dòng tối đa cần lấy.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Notification Service.</returns>
    Task<HttpResponseMessage> ListTenantNotificationsAsync(
        Guid tenantId,
        string? type,
        bool? unreadOnly,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward PUT mark-read notification theo tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu notification.</param>
    /// <param name="body">Request body cần relay sang Notification Service.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Notification Service.</returns>
    Task<HttpResponseMessage> MarkTenantNotificationsReadAsync(
        Guid tenantId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken);
}
