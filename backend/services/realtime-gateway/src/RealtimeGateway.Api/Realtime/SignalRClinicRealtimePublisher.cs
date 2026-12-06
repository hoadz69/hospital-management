using Microsoft.AspNetCore.SignalR;
using RealtimeGateway.Api.Hubs;
using RealtimeGateway.Application.Realtime;
using RealtimeGateway.Domain.Events;

namespace RealtimeGateway.Api.Realtime;

/// <summary>
/// Bản cài đặt SignalR thực tế cho <see cref="IClinicRealtimePublisher"/> đẩy sự kiện tới đúng tenant group qua <see cref="IHubContext{THub}"/>.
/// </summary>
public sealed class SignalRClinicRealtimePublisher : IClinicRealtimePublisher
{
    private readonly IHubContext<ClinicEventsHub> _hubContext;

    /// <summary>
    /// Khởi tạo publisher gắn với SignalR Hub context của <see cref="ClinicEventsHub"/>.
    /// </summary>
    /// <param name="hubContext">SignalR Hub context dùng để phát sự kiện tới client group.</param>
    public SignalRClinicRealtimePublisher(IHubContext<ClinicEventsHub> hubContext)
    {
        _hubContext = hubContext;
    }

    /// <inheritdoc />
    public async Task<string> PublishAsync(ClinicRealtimeEnvelope envelope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);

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
        await _hubContext.Clients
            .Group(tenantGroup)
            .SendAsync(envelope.EventName, envelope, cancellationToken);

        return tenantGroup;
    }
}
