using RealtimeGateway.Domain.Events;

namespace RealtimeGateway.Application.Realtime;

/// <summary>
/// Port phát sự kiện realtime theo phạm vi tenant từ Realtime Gateway tới các kết nối đang lắng nghe.
/// </summary>
public interface IClinicRealtimePublisher
{
    /// <summary>
    /// Phát một phong bì sự kiện realtime tới đúng SignalR group của tenant sở hữu sự kiện.
    /// </summary>
    /// <param name="envelope">Phong bì sự kiện realtime đã hợp lệ theo tenant.</param>
    /// <param name="cancellationToken">Token hủy thao tác gửi sự kiện.</param>
    /// <returns>Tên tenant group đã nhận sự kiện sau khi phát thành công.</returns>
    Task<string> PublishAsync(ClinicRealtimeEnvelope envelope, CancellationToken cancellationToken = default);
}
