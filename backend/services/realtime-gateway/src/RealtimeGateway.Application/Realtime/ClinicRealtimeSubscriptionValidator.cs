using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Authorization;
using RealtimeGateway.Domain.Events;

namespace RealtimeGateway.Application.Realtime;

/// <summary>
/// Ngữ cảnh đăng ký kênh realtime đã được xác thực hợp lệ cho một kết nối.
/// </summary>
/// <param name="TenantId">ID tenant đã xác thực (không rỗng).</param>
/// <param name="Role">Vai trò hợp lệ đã chuẩn hóa theo contract RBAC.</param>
/// <param name="TenantGroup">Tên SignalR group gắn với tenant.</param>
public sealed record ClinicRealtimeSubscriptionContext(
    Guid TenantId,
    string Role,
    string TenantGroup);

/// <summary>
/// Bộ kiểm tra điều kiện đăng ký kênh realtime, bảo đảm có tenantId hợp lệ và vai trò được phép.
/// </summary>
public sealed class ClinicRealtimeSubscriptionValidator
{
    // Kênh clinic-events chứa lịch hẹn, thông báo và KPI nội bộ của phòng khám,
    // nên chỉ vai trò quản trị (owner/clinic admin) được đăng ký; public.tenant (website công khai) bị chặn.
    private static readonly HashSet<string> AllowedRoles = new(
        [RoleNames.OwnerSuperAdmin, RoleNames.ClinicAdmin],
        StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Kiểm tra tenantId và vai trò của kết nối realtime trước khi cho phép tham gia tenant group.
    /// </summary>
    /// <param name="tenantId">ID tenant được yêu cầu gắn với kết nối realtime.</param>
    /// <param name="role">Vai trò RBAC của kết nối realtime.</param>
    /// <returns>Kết quả chứa <see cref="ClinicRealtimeSubscriptionContext"/> nếu hợp lệ hoặc lỗi validation chi tiết.</returns>
    public Result<ClinicRealtimeSubscriptionContext> Validate(Guid tenantId, string? role)
    {
        var errors = new Dictionary<string, string[]>();

        if (tenantId == Guid.Empty)
        {
            errors["tenantId"] = ["Tenant id must be a non-empty GUID for realtime subscriptions."];
        }

        string? normalizedRole = null;
        if (string.IsNullOrWhiteSpace(role))
        {
            errors["role"] = ["Role is required for realtime subscriptions."];
        }
        else
        {
            var trimmed = role.Trim().ToLowerInvariant();
            if (!AllowedRoles.Contains(trimmed))
            {
                errors["role"] = [$"Role '{role}' is not allowed to subscribe to clinic realtime events."];
            }
            else
            {
                normalizedRole = trimmed;
            }
        }

        if (errors.Count > 0)
        {
            return Result<ClinicRealtimeSubscriptionContext>.Failure(RealtimeGatewayErrors.Validation(errors));
        }

        return Result<ClinicRealtimeSubscriptionContext>.Success(new ClinicRealtimeSubscriptionContext(
            tenantId,
            normalizedRole!,
            TenantRealtimeGroup.ForTenant(tenantId)));
    }

    /// <summary>
    /// Kiểm tra yêu cầu tham gia kênh tenant tường minh: tenant yêu cầu phải trùng tenant context của kết nối.
    /// Kết nối không có tenant context hợp lệ luôn bị từ chối (không cho client tự chọn tenant).
    /// </summary>
    /// <param name="connectionTenantId">Tenant đã resolve từ pipeline HTTP (header hoặc JWT claim) của kết nối.</param>
    /// <param name="requestedTenantId">Tenant client yêu cầu tham gia.</param>
    /// <param name="role">Vai trò RBAC của kết nối realtime.</param>
    /// <returns>Kết quả chứa <see cref="ClinicRealtimeSubscriptionContext"/> nếu hợp lệ hoặc lỗi validation chi tiết.</returns>
    public Result<ClinicRealtimeSubscriptionContext> ValidateJoin(Guid connectionTenantId, Guid requestedTenantId, string? role)
    {
        if (connectionTenantId == Guid.Empty || connectionTenantId != requestedTenantId)
        {
            return Result<ClinicRealtimeSubscriptionContext>.Failure(RealtimeGatewayErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["tenantId"] = ["Requested tenant id must match the active connection tenant context."]
                }));
        }

        return Validate(requestedTenantId, role);
    }
}

/// <summary>
/// Danh sách mã lỗi chuẩn của Realtime Gateway Application layer.
/// </summary>
public static class RealtimeGatewayErrors
{
    /// <summary>
    /// Tạo lỗi validation có chi tiết theo từng trường cho yêu cầu realtime.
    /// </summary>
    /// <param name="details">Danh sách lỗi chi tiết theo tên trường.</param>
    /// <returns>Thể hiện <see cref="Error"/> chuẩn của Realtime Gateway.</returns>
    public static Error Validation(IReadOnlyDictionary<string, string[]> details) => new(
        "realtime.validation",
        "Realtime subscription or publish request is invalid.",
        details);
}
