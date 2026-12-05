using System.Security.Claims;
using ClinicSaaS.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.SignalR;
using RealtimeGateway.Application.Realtime;

namespace RealtimeGateway.Api.Hubs;

/// <summary>
/// SignalR Hub điều phối kênh sự kiện realtime theo phạm vi tenant cho booking, notification và dashboard KPI.
/// </summary>
public sealed class ClinicEventsHub : Hub
{
    private const string ClinicRoleHeaderName = "X-Clinic-Role";
    private const string OwnerRoleHeaderName = "X-Owner-Role";

    private readonly ClinicRealtimeSubscriptionValidator _validator;
    private readonly ITenantContextAccessor _tenantContextAccessor;

    /// <summary>
    /// Khởi tạo SignalR Hub với bộ kiểm tra đăng ký và accessor ngữ cảnh tenant.
    /// </summary>
    /// <param name="validator">Bộ kiểm tra tenantId và vai trò cho kết nối realtime.</param>
    /// <param name="tenantContextAccessor">Accessor chứa tenant context đã resolve từ HTTP pipeline.</param>
    public ClinicEventsHub(
        ClinicRealtimeSubscriptionValidator validator,
        ITenantContextAccessor tenantContextAccessor)
    {
        _validator = validator;
        _tenantContextAccessor = tenantContextAccessor;
    }

    /// <summary>
    /// Kiểm tra ngữ cảnh tenant và vai trò khi client mở kết nối, sau đó đưa kết nối vào đúng tenant group.
    /// </summary>
    /// <returns>Task hoàn tất khi kết nối được thêm vào tenant group hợp lệ.</returns>
    public override async Task OnConnectedAsync()
    {
        var tenantId = ResolveTenantId();
        var role = ResolveRole();
        var validation = _validator.Validate(tenantId, role);

        if (!validation.IsSuccess)
        {
            throw new HubException(validation.Error.Message);
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            validation.Value!.TenantGroup,
            Context.ConnectionAborted);

        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Cho phép client xác nhận tham gia tường minh vào kênh tenant sau khi kiểm tra tenantId và vai trò.
    /// </summary>
    /// <param name="tenantId">ID tenant muốn đăng ký lắng nghe (không được rỗng).</param>
    /// <param name="role">Vai trò RBAC của kết nối realtime.</param>
    /// <returns>Tên tenant group đã được gắn cho kết nối hiện tại.</returns>
    public async Task<string> JoinTenantChannelAsync(Guid tenantId, string role)
    {
        var resolvedTenantId = ResolveTenantId();
        if (resolvedTenantId != Guid.Empty && resolvedTenantId != tenantId)
        {
            throw new HubException("Requested tenant id does not match the active connection tenant context.");
        }

        var validation = _validator.Validate(tenantId, role);
        if (!validation.IsSuccess)
        {
            throw new HubException(validation.Error.Message);
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            validation.Value!.TenantGroup,
            Context.ConnectionAborted);

        return validation.Value.TenantGroup;
    }

    private Guid ResolveTenantId()
    {
        if (Guid.TryParse(_tenantContextAccessor.Current.TenantId, out var contextTenantId))
        {
            return contextTenantId;
        }

        var httpContext = Context.GetHttpContext();
        var headerTenantId = httpContext?.Request.Headers[TenantContextMiddleware.TenantHeaderName].FirstOrDefault();
        return Guid.TryParse(headerTenantId, out var parsedHeaderTenantId)
            ? parsedHeaderTenantId
            : Guid.Empty;
    }

    private string? ResolveRole()
    {
        var claimRole = Context.User?.FindFirst(ClaimTypes.Role)?.Value
            ?? Context.User?.FindFirst("role")?.Value;
        if (!string.IsNullOrWhiteSpace(claimRole))
        {
            return claimRole;
        }

        var httpContext = Context.GetHttpContext();
        return httpContext?.Request.Headers[ClinicRoleHeaderName].FirstOrDefault()
            ?? httpContext?.Request.Headers[OwnerRoleHeaderName].FirstOrDefault();
    }
}
