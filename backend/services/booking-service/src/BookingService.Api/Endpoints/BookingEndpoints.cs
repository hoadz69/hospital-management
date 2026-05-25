using BookingService.Application;
using BookingService.Application.Appointments;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using System.Text.Json;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace BookingService.Api.Endpoints;

/// <summary>
/// Map cac endpoint REST cho Booking Service: lich hen kham benh.
/// Tat ca endpoint yeu cau tenant context qua route parameter tenantId.
/// </summary>
public static class BookingEndpoints
{
    public static void MapBookingEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/tenants/{tenantId:guid}/appointments")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

        var patientPortalGroup = app.MapGroup("/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

        group.MapGet("/", async (Guid tenantId, DateOnly? date, DateOnly? from, DateOnly? to, BookingHandler handler) =>
        {
            if (from.HasValue != to.HasValue)
            {
                return Results.BadRequest(new { error = "from va to phai duoc truyen cung nhau." });
            }

            if (from.HasValue && to.HasValue && from.Value > to.Value)
            {
                return Results.BadRequest(new { error = "from phai nho hon hoac bang to." });
            }

            var items = from.HasValue && to.HasValue
                ? await handler.ListAppointmentsAsync(tenantId, from.Value, to.Value)
                : await handler.ListAppointmentsAsync(tenantId, date ?? DateOnly.FromDateTime(DateTime.UtcNow));
            return Results.Ok(new { items, total = items.Count });
        });

        group.MapGet("/{appointmentId:guid}", async (Guid tenantId, Guid appointmentId, BookingHandler handler) =>
        {
            var entity = await handler.GetAppointmentAsync(tenantId, appointmentId);
            return entity is null ? Results.NotFound() : Results.Ok(entity);
        });

        group.MapPost("/", async (Guid tenantId, CreateAppointmentRequest request, BookingHandler handler) =>
        {
            var entity = await handler.CreateAppointmentAsync(
                tenantId, request.PatientName, request.PatientPhone,
                request.ServiceId, request.ServiceName, request.StaffId, request.StaffName,
                request.Date, request.StartTime, request.EndTime,
                request.Source, request.Notes);
            return Results.Created($"/api/tenants/{tenantId}/appointments/{entity.Id}", entity);
        });

        group.MapPatch("/{appointmentId:guid}/status", async (Guid tenantId, Guid appointmentId, UpdateStatusRequest request, BookingHandler handler) =>
        {
            var entity = await handler.UpdateStatusAsync(tenantId, appointmentId, request.Status);
            return entity is null ? Results.NotFound() : Results.Ok(entity);
        });

        // Đọc lịch sử lịch hẹn patient portal từ read-model Booking; không ghi rating, rebook hay notification trong route này.
        patientPortalGroup.MapGet("/", async (Guid tenantId, Guid patientId, int? limit, BookingHandler handler) =>
        {
            var items = await handler.ListPatientAppointmentHistoryAsync(tenantId, patientId, limit ?? 20);
            return Results.Ok(new
            {
                items = items.Select(PatientAppointmentHistoryResponse.FromEntry).ToArray(),
                total = items.Count
            });
        });

        // Đọc chi tiết một lịch hẹn patient portal trong đúng tenant/bệnh nhân.
        patientPortalGroup.MapGet("/{appointmentId:guid}", async (Guid tenantId, Guid patientId, Guid appointmentId, BookingHandler handler) =>
        {
            var item = await handler.GetPatientAppointmentHistoryAsync(tenantId, patientId, appointmentId);
            return item is null ? Results.NotFound() : Results.Ok(PatientAppointmentHistoryResponse.FromEntry(item));
        });
    }

    private static ValueTask<object?> EnsureTenantRouteMatchesContextAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var routeTenantId = context.HttpContext.Request.RouteValues["tenantId"]?.ToString();
        var tenantContextAccessor = context.HttpContext.RequestServices.GetRequiredService<ITenantContextAccessor>();

        if (!string.Equals(routeTenantId, tenantContextAccessor.Current.TenantId, StringComparison.OrdinalIgnoreCase))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Tenant context does not match the tenant route parameter.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Tenant scope mismatch"));
        }

        return next(context);
    }

    private static ValueTask<object?> RequireClinicAdminWhenRoleIsPresentAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var userContext = context.HttpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var clinicRoleHeader = context.HttpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(clinicRoleHeader);
        var headerIsClinicAdmin = IsClinicAdminRole(clinicRoleHeader);

        if ((headerHasRole && !headerIsClinicAdmin)
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.ClinicAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Clinic Admin role is required for tenant Booking endpoints.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Clinic role required"));
        }

        return next(context);
    }

    private static bool IsClinicAdminRole(string? role)
    {
        return string.Equals(role, RoleNames.ClinicAdmin, StringComparison.Ordinal)
            || string.Equals(role, "ClinicAdmin", StringComparison.Ordinal);
    }
}

/// <summary>
/// Request body tao moi lich hen kham benh.
/// </summary>
/// <param name="PatientName">Ten benh nhan bat buoc.</param>
/// <param name="PatientPhone">So dien thoai benh nhan bat buoc.</param>
/// <param name="ServiceId">ID dich vu tu Catalog.</param>
/// <param name="ServiceName">Ten dich vu (denormalized de hien thi).</param>
/// <param name="StaffId">ID nhan su tu Catalog.</param>
/// <param name="StaffName">Ten nhan su (denormalized de hien thi).</param>
/// <param name="Date">Ngay hen kham.</param>
/// <param name="StartTime">Gio bat dau.</param>
/// <param name="EndTime">Gio ket thuc.</param>
/// <param name="Source">Nguon dat lich (online, phone, walk_in, referral).</param>
/// <param name="Notes">Ghi chu cua benh nhan.</param>
public sealed record CreateAppointmentRequest(
    string PatientName, string PatientPhone,
    Guid ServiceId, string ServiceName, Guid StaffId, string StaffName,
    DateOnly Date, TimeOnly StartTime, TimeOnly EndTime,
    string Source, string Notes);

/// <summary>
/// Request body cap nhat trang thai lich hen.
/// </summary>
/// <param name="Status">Trang thai moi (confirmed, waiting, in_progress, completed, cancelled, no_show).</param>
public sealed record UpdateStatusRequest(string Status);

/// <summary>
/// Response lịch hẹn patient portal đã được tenant/patient-scope.
/// </summary>
/// <param name="Id">ID lịch hẹn.</param>
/// <param name="TenantId">Tenant sở hữu bệnh nhân và lịch hẹn.</param>
/// <param name="PatientId">Bệnh nhân mà lịch hẹn thuộc về.</param>
/// <param name="AppointmentDate">Ngày hẹn theo lịch phòng khám.</param>
/// <param name="StartTime">Giờ bắt đầu lịch hẹn.</param>
/// <param name="EndTime">Giờ kết thúc lịch hẹn.</param>
/// <param name="DoctorName">Tên bác sĩ hoặc nhân sự phụ trách.</param>
/// <param name="DoctorInitials">Tên viết tắt an toàn để UI hiển thị avatar chữ.</param>
/// <param name="ServiceName">Tên dịch vụ khám/điều trị.</param>
/// <param name="Status">Nhãn trạng thái hiển thị cho bệnh nhân.</param>
/// <param name="StatusGroup">Nhóm trạng thái dùng cho filter patient portal.</param>
/// <param name="Actions">Danh sách action UI được phép hiển thị.</param>
/// <param name="Notes">Ghi chú an toàn để hiển thị cho bệnh nhân.</param>
public sealed record PatientAppointmentHistoryResponse(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    DateOnly AppointmentDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string DoctorName,
    string DoctorInitials,
    string ServiceName,
    string Status,
    string StatusGroup,
    IReadOnlyList<string> Actions,
    string Notes)
{
    private static readonly JsonSerializerOptions ActionJsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Chuyển read-model lịch hẹn nội bộ sang response contract trả qua HTTP.
    /// </summary>
    /// <param name="entry">Read-model lịch hẹn đã đọc từ Application/Repository.</param>
    /// <returns>Response contract tương ứng để serialize cho client.</returns>
    public static PatientAppointmentHistoryResponse FromEntry(PatientAppointmentHistoryEntry entry) => new(
        entry.Id,
        entry.TenantId,
        entry.PatientId,
        entry.AppointmentDate,
        entry.StartTime,
        entry.EndTime,
        entry.DoctorName,
        entry.DoctorInitials,
        entry.ServiceName,
        entry.Status,
        entry.StatusGroup,
        ParseActions(entry.ActionsJson),
        entry.Notes);

    private static IReadOnlyList<string> ParseActions(string actionsJson)
    {
        if (string.IsNullOrWhiteSpace(actionsJson))
            return [];

        return JsonSerializer.Deserialize<string[]>(actionsJson, ActionJsonOptions) ?? [];
    }
}
