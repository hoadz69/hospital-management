using System.Collections.Concurrent;
using RealtimeGateway.Application.Realtime;
using RealtimeGateway.Domain.Events;

namespace RealtimeGateway.Infrastructure.Realtime;

/// <summary>
/// Bản cài đặt in-memory cho <see cref="IClinicRealtimePublisher"/> dùng cho môi trường dev/test và kiểm chứng cô lập theo tenant group.
/// </summary>
public sealed class InMemoryClinicRealtimePublisher : IClinicRealtimePublisher
{
    private readonly ConcurrentDictionary<string, ConcurrentQueue<ClinicRealtimeEnvelope>> _envelopesByGroup =
        new(StringComparer.Ordinal);

    /// <summary>
    /// Phát sự kiện realtime vào đúng hàng đợi theo tenant group của phong bì sự kiện.
    /// </summary>
    /// <param name="envelope">Phong bì sự kiện realtime đã chứa tenantId và eventName hợp lệ.</param>
    /// <param name="cancellationToken">Token hủy thao tác phát sự kiện.</param>
    /// <returns>Tên SignalR tenant group đích đã nhận sự kiện.</returns>
    public Task<string> PublishAsync(ClinicRealtimeEnvelope envelope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        cancellationToken.ThrowIfCancellationRequested();

        if (envelope.TenantId == Guid.Empty)
        {
            throw new ArgumentException("Tenant id must be a non-empty GUID.", nameof(envelope));
        }

        if (!ClinicRealtimeEventNames.IsSupported(envelope.EventName))
        {
            throw new ArgumentException(
                $"Realtime event '{envelope.EventName}' is not supported.",
                nameof(envelope));
        }

        var tenantGroup = TenantRealtimeGroup.ForTenant(envelope.TenantId);
        var queue = _envelopesByGroup.GetOrAdd(tenantGroup, static _ => new ConcurrentQueue<ClinicRealtimeEnvelope>());
        queue.Enqueue(envelope);

        return Task.FromResult(tenantGroup);
    }

    /// <summary>
    /// Lấy danh sách bất biến các sự kiện đã phát vào group của một tenant cụ thể.
    /// </summary>
    /// <param name="tenantId">ID tenant cần đọc danh sách sự kiện đã phát (không được rỗng).</param>
    /// <returns>Danh sách các phong bì sự kiện đã phát theo thứ tự FIFO của tenant.</returns>
    public IReadOnlyList<ClinicRealtimeEnvelope> GetPublishedForTenant(Guid tenantId)
    {
        var tenantGroup = TenantRealtimeGroup.ForTenant(tenantId);
        return GetPublishedForGroup(tenantGroup);
    }

    /// <summary>
    /// Lấy danh sách bất biến các sự kiện đã phát vào một tên group cụ thể.
    /// </summary>
    /// <param name="tenantGroup">Tên tenant group cần tra cứu.</param>
    /// <returns>Danh sách các phong bì sự kiện đã phát cho group đó.</returns>
    public IReadOnlyList<ClinicRealtimeEnvelope> GetPublishedForGroup(string tenantGroup)
    {
        if (string.IsNullOrWhiteSpace(tenantGroup))
        {
            return [];
        }

        return _envelopesByGroup.TryGetValue(tenantGroup, out var queue)
            ? queue.ToArray()
            : [];
    }
}
