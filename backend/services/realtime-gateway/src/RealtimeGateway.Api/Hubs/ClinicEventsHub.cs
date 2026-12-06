using System.Security.Claims;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using Microsoft.AspNetCore.SignalR;
using RealtimeGateway.Application.Realtime;

namespace RealtimeGateway.Api.Hubs;

/// <summary>
/// SignalR Hub điều phối kênh sự kiện realtime theo phạm vi tenant cho booking, notification và dashboard KPI.
/// </summary>
public sealed class ClinicEventsHub : Hub
{
    private const string ConnectionTenantItemKey = "ClinicSaaS.Realtime.ConnectionTenantId";
    private const string ConnectionRoleItemKey = "ClinicSaaS.Realtime.ConnectionRole";

    private readonly ClinicRealtimeSubscriptionValidator _validator;
    private readonly ITenantContextAccessor _tenantContextAccessor;
    private readonly IUserContextAccessor _userContextAccessor;

    /// <summary>
    /// Khởi tạo SignalR Hub với bộ kiểm tra đăng ký và các accessor ngữ cảnh tenant/user.
    /// </summary>
    /// <param name="validator">Bộ kiểm tra tenantId và vai trò cho kết nối realtime.</param>
    /// <param name="tenantContextAccessor">Accessor chứa tenant context đã resolve từ HTTP pipeline.</param>
    /// <param name="userContextAccessor">Accessor chứa user context đã resolve từ HTTP pipeline hoặc JWT access_token.</param>
    public ClinicEventsHub(
        ClinicRealtimeSubscriptionValidator validator,
        ITenantContextAccessor tenantContextAccessor,
        IUserContextAccessor userContextAccessor)
    {
        _validator = validator;
        _tenantContextAccessor = tenantContextAccessor;
        _userContextAccessor = userContextAccessor;
    }

    /// <summary>
    /// Kiểm tra ngữ cảnh tenant và vai trò khi client mở kết nối, sau đó đưa kết nối vào đúng tenant group.
    /// </summary>
    /// <returns>Task hoàn tất khi kết nối được thêm vào tenant group hợp lệ.</returns>
    public override async Task OnConnectedAsync()
    {
        var httpContext = Context.GetHttpContext();
        if (httpContext?.Items.TryGetValue(AuthRbacPlaceholderMiddleware.RoleConflictItemKey, out var conflictObj) == true
            && conflictObj is string conflictReason
            && !string.IsNullOrWhiteSpace(conflictReason))
        {
            throw new HubException(conflictReason);
        }

        if (httpContext is not null
            && !ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext)
            && Context.User?.Identity?.IsAuthenticated != true
            && !_userContextAccessor.Current.IsAuthenticated)
        {
            throw new HubException("Authenticated JWT is required to connect to realtime hub.");
        }

        var tenantId = ResolveTenantId();
        var role = ResolveRole();
        if (string.Equals(role, RoleNames.Patient, StringComparison.OrdinalIgnoreCase))
        {
            throw new HubException($"Role '{RoleNames.Patient}' is not allowed to subscribe to clinic realtime events.");
        }

        var validation = _validator.Validate(tenantId, role);

        if (!validation.IsSuccess)
        {
            throw new HubException(validation.Error.Message);
        }

        Context.Items[ConnectionTenantItemKey] = validation.Value!.TenantId;
        Context.Items[ConnectionRoleItemKey] = validation.Value.Role;

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            validation.Value.TenantGroup,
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
        var connectionRole = ResolveRole();
        if (!string.IsNullOrWhiteSpace(role)
            && !string.IsNullOrWhiteSpace(connectionRole)
            && !string.Equals(connectionRole.Trim(), role.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new HubException("Requested role does not match the active connection role context.");
        }

        // Luôn so khớp với tenant context của kết nối; không cho client tự chọn tenant khi context rỗng.
        var validation = _validator.ValidateJoin(ResolveTenantId(), tenantId, role);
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
        if (Context.Items.TryGetValue(ConnectionTenantItemKey, out var cachedTenant)
            && cachedTenant is Guid cachedTenantId
            && cachedTenantId != Guid.Empty)
        {
            return cachedTenantId;
        }

        if (Guid.TryParse(_tenantContextAccessor.Current.TenantId, out var contextTenantId))
        {
            return contextTenantId;
        }

        var httpContext = Context.GetHttpContext();
        if (httpContext?.Items.TryGetValue(TenantContextMiddleware.ContextItemKey, out var itemTenant) == true
            && itemTenant is TenantContext tenantContext
            && Guid.TryParse(tenantContext.TenantId, out var itemTenantId))
        {
            return itemTenantId;
        }

        var requestTenantId = httpContext?.RequestServices.GetService<ITenantContextAccessor>()?.Current.TenantId;
        if (Guid.TryParse(requestTenantId, out var parsedRequestTenantId))
        {
            return parsedRequestTenantId;
        }

        var headerTenantId = httpContext?.Request.Headers[TenantContextMiddleware.TenantHeaderName].FirstOrDefault();
        return Guid.TryParse(headerTenantId, out var parsedHeaderTenantId)
            ? parsedHeaderTenantId
            : Guid.Empty;
    }

    private string? ResolveRole()
    {
        if (Context.Items.TryGetValue(ConnectionRoleItemKey, out var cachedRole)
            && cachedRole is string cachedRoleValue
            && !string.IsNullOrWhiteSpace(cachedRoleValue))
        {
            return cachedRoleValue;
        }

        var claimRole = Context.User?.FindFirst(ClaimTypes.Role)?.Value
            ?? Context.User?.FindFirst("role")?.Value
            ?? Context.User?.FindFirst("roles")?.Value;
        if (!string.IsNullOrWhiteSpace(claimRole))
        {
            return claimRole.Trim();
        }

        var accessorRole = SelectPrimaryRole(_userContextAccessor.Current.Roles);
        if (!string.IsNullOrWhiteSpace(accessorRole))
        {
            return accessorRole;
        }

        var httpContext = Context.GetHttpContext();
        if (httpContext?.Items.TryGetValue(AuthRbacPlaceholderMiddleware.ContextItemKey, out var authItem) == true
            && authItem is AuthRbacPlaceholderContext authContext)
        {
            var contextRole = SelectPrimaryRole(authContext.UserContext.Roles);
            if (!string.IsNullOrWhiteSpace(contextRole))
            {
                return contextRole;
            }
        }

        var requestRoles = httpContext?.RequestServices.GetService<IUserContextAccessor>()?.Current.Roles;
        var requestRole = SelectPrimaryRole(requestRoles);
        if (!string.IsNullOrWhiteSpace(requestRole))
        {
            return requestRole;
        }

        if (!ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext))
        {
            return null;
        }

        var clinicHeaderRole = httpContext?.Request.Headers[AuthRbacPlaceholderMiddleware.ClinicRoleHeaderName].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(clinicHeaderRole))
        {
            return clinicHeaderRole.Trim();
        }

        var ownerHeaderRole = httpContext?.Request.Headers[AuthRbacPlaceholderMiddleware.OwnerRoleHeaderName].FirstOrDefault();
        return string.IsNullOrWhiteSpace(ownerHeaderRole)
            ? null
            : ownerHeaderRole.Trim();
    }

    private static string? SelectPrimaryRole(IReadOnlyCollection<string>? roles)
    {
        if (roles is null || roles.Count == 0)
        {
            return null;
        }

        return roles.FirstOrDefault(role =>
                string.Equals(role, RoleNames.OwnerSuperAdmin, StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, RoleNames.ClinicAdmin, StringComparison.OrdinalIgnoreCase))
            ?? roles.FirstOrDefault(role => !string.IsNullOrWhiteSpace(role));
    }
}
