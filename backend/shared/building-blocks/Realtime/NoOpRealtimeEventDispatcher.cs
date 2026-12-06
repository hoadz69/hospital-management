using ClinicSaaS.Contracts.Realtime;

namespace ClinicSaaS.BuildingBlocks.Realtime;

/// <summary>
/// Cài đặt no-op cho <see cref="IRealtimeEventDispatcher"/> khi service chưa cấu hình <c>REALTIME_GATEWAY_URL</c> hoặc đang chạy unit test độc lập.
/// </summary>
public sealed class NoOpRealtimeEventDispatcher : IRealtimeEventDispatcher
{
    /// <summary>
    /// Thể hiện singleton dùng chung không tạo cấp phát dư thừa.
    /// </summary>
    public static NoOpRealtimeEventDispatcher Instance { get; } = new();

    /// <inheritdoc />
    public Task DispatchAsync(
        Guid tenantId,
        string eventName,
        object? payload = null,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
