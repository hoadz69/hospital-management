namespace RealtimeGateway.Domain.Events;

/// <summary>
/// Phong bì chuẩn hóa dữ liệu sự kiện realtime gửi tới các client trong cùng tenant group.
/// </summary>
/// <param name="EventId">ID duy nhất của sự kiện để client chống trùng lặp và truy vết.</param>
/// <param name="TenantId">ID tenant sở hữu sự kiện (không được rỗng).</param>
/// <param name="EventName">Tên sự kiện chuẩn thuộc <see cref="ClinicRealtimeEventNames"/>.</param>
/// <param name="OccurredAtUtc">Thời điểm phát sinh sự kiện theo chuẩn UTC.</param>
/// <param name="CorrelationId">Correlation ID liên kết log/trace nếu có.</param>
/// <param name="Payload">Dữ liệu nghiệp vụ an toàn gắn kèm sự kiện.</param>
public sealed record ClinicRealtimeEnvelope(
    Guid EventId,
    Guid TenantId,
    string EventName,
    DateTimeOffset OccurredAtUtc,
    string? CorrelationId,
    object? Payload)
{
    /// <summary>
    /// Tên SignalR group đích tương ứng với tenant sở hữu sự kiện.
    /// </summary>
    public string TenantGroup => TenantRealtimeGroup.ForTenant(TenantId);

    /// <summary>
    /// Khởi tạo phong bì sự kiện realtime đã kiểm tra đầy đủ invariant về tenant và tên sự kiện.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu sự kiện (không được rỗng).</param>
    /// <param name="eventName">Tên sự kiện phải nằm trong <see cref="ClinicRealtimeEventNames"/>.</param>
    /// <param name="payload">Payload sự kiện gửi tới client.</param>
    /// <param name="correlationId">Correlation ID truy vết nếu có.</param>
    /// <param name="occurredAtUtc">Thời điểm phát sinh sự kiện; mặc định lấy UTC hiện tại.</param>
    /// <returns>Thể hiện <see cref="ClinicRealtimeEnvelope"/> hợp lệ.</returns>
    public static ClinicRealtimeEnvelope Create(
        Guid tenantId,
        string eventName,
        object? payload = null,
        string? correlationId = null,
        DateTimeOffset? occurredAtUtc = null)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("Tenant id must be a non-empty GUID.", nameof(tenantId));
        }

        if (!ClinicRealtimeEventNames.IsSupported(eventName))
        {
            throw new ArgumentException(
                $"Realtime event '{eventName}' is not supported.",
                nameof(eventName));
        }

        var normalizedCorrelationId = string.IsNullOrWhiteSpace(correlationId)
            ? null
            : correlationId.Trim();

        return new ClinicRealtimeEnvelope(
            Guid.NewGuid(),
            tenantId,
            eventName.Trim(),
            occurredAtUtc ?? DateTimeOffset.UtcNow,
            normalizedCorrelationId,
            payload);
    }
}
