using BookingService.Application;

namespace BookingService.Api.Endpoints;

/// <summary>
/// Map cac endpoint REST cho Booking Service: lich hen kham benh.
/// Tat ca endpoint yeu cau tenant context qua route parameter tenantId.
/// </summary>
public static class BookingEndpoints
{
    public static void MapBookingEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/tenants/{tenantId:guid}/appointments");

        group.MapGet("/", async (Guid tenantId, DateOnly? date, BookingHandler handler) =>
        {
            var queryDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
            var items = await handler.ListAppointmentsAsync(tenantId, queryDate);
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
