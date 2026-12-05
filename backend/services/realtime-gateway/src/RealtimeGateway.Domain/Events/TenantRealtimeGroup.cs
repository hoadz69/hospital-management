namespace RealtimeGateway.Domain.Events;

/// <summary>
/// Helper chuẩn hóa tên SignalR group theo phạm vi tenant để bảo đảm cô lập dữ liệu realtime.
/// </summary>
public static class TenantRealtimeGroup
{
    private const string Prefix = "tenant:";

    /// <summary>
    /// Tạo tên SignalR group duy nhất cho một tenant cụ thể.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu kênh realtime (không được rỗng).</param>
    /// <returns>Tên group theo định dạng chuẩn <c>tenant:{tenantId}</c>.</returns>
    public static string ForTenant(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("Tenant id must be a non-empty GUID.", nameof(tenantId));
        }

        return $"{Prefix}{tenantId:D}";
    }

    /// <summary>
    /// Tạo tên SignalR group kết hợp phạm vi tenant và vai trò truy cập.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu kênh realtime (không được rỗng).</param>
    /// <param name="role">Vai trò đã chuẩn hóa của người nghe trong tenant.</param>
    /// <returns>Tên group theo định dạng chuẩn <c>tenant:{tenantId}:{role}</c>.</returns>
    public static string ForTenantRole(Guid tenantId, string role)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("Tenant id must be a non-empty GUID.", nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(role))
        {
            throw new ArgumentException("Role is required to build a tenant role group.", nameof(role));
        }

        return $"{Prefix}{tenantId:D}:{role.Trim().ToLowerInvariant()}";
    }
}
