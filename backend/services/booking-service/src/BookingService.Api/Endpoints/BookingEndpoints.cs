using BookingService.Application;
using BookingService.Application.Appointments;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using System.Text;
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
            .RequireRole(RoleNames.ClinicAdmin, RoleNames.Patient)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminOrMatchingPatientAsync);

        app.MapPost("/api/public/tenants/{tenantId:guid}/appointments", async (
            Guid tenantId,
            CreateAppointmentRequest request,
            BookingHandler handler) =>
        {
            if (tenantId == Guid.Empty)
            {
                return Results.BadRequest(new { error = "Tenant context bat buoc." });
            }

            try
            {
                var source = string.IsNullOrWhiteSpace(request.Source) ? "online" : request.Source.Trim();
                var entity = await handler.CreateAppointmentAsync(
                    tenantId, request.PatientName, request.PatientPhone,
                    request.ServiceId, request.ServiceName, request.StaffId, request.StaffName,
                    request.Date, request.StartTime, request.EndTime,
                    source, request.Notes);
                return Results.Created($"/api/tenants/{tenantId}/appointments/{entity.Id}", entity);
            }
            catch (ArgumentException error)
            {
                return Results.BadRequest(new { error = error.Message });
            }
        })
            .AllowPlatformScope()
            .AllowAnonymous()
            .WithTags("Public Booking")
            .WithName("PublicCreateAppointment")
            .WithSummary("Creates a clinic appointment from anonymous public website booking flow.");

        group.MapGet("/", async (
            Guid tenantId,
            DateOnly? date,
            DateOnly? from,
            DateOnly? to,
            Guid? staffId,
            Guid? serviceId,
            string? status,
            BookingHandler handler) =>
        {
            if (from.HasValue != to.HasValue)
            {
                return Results.BadRequest(new { error = "from va to phai duoc truyen cung nhau." });
            }

            if (from.HasValue && to.HasValue && from.Value > to.Value)
            {
                return Results.BadRequest(new { error = "from phai nho hon hoac bang to." });
            }

            try
            {
                var filter = new AppointmentListFilter(staffId, serviceId, status);
                var items = from.HasValue && to.HasValue
                    ? await handler.ListAppointmentsAsync(tenantId, from.Value, to.Value, filter)
                    : await handler.ListAppointmentsAsync(tenantId, date ?? DateOnly.FromDateTime(DateTime.UtcNow), filter);
                return Results.Ok(new { items, total = items.Count });
            }
            catch (ArgumentException error)
            {
                return Results.BadRequest(new { error = error.Message });
            }
        });

        group.MapGet("/{appointmentId:guid}", async (Guid tenantId, Guid appointmentId, BookingHandler handler) =>
        {
            var entity = await handler.GetAppointmentAsync(tenantId, appointmentId);
            return entity is null ? Results.NotFound() : Results.Ok(entity);
        });

        group.MapPost("/", async (Guid tenantId, CreateAppointmentRequest request, BookingHandler handler) =>
        {
            try
            {
                var entity = await handler.CreateAppointmentAsync(
                    tenantId, request.PatientName, request.PatientPhone,
                    request.ServiceId, request.ServiceName, request.StaffId, request.StaffName,
                    request.Date, request.StartTime, request.EndTime,
                    request.Source, request.Notes);
                return Results.Created($"/api/tenants/{tenantId}/appointments/{entity.Id}", entity);
            }
            catch (ArgumentException error)
            {
                return Results.BadRequest(new { error = error.Message });
            }
        });

        group.MapPatch("/{appointmentId:guid}/status", async (Guid tenantId, Guid appointmentId, UpdateStatusRequest request, BookingHandler handler) =>
        {
            try
            {
                var entity = await handler.UpdateStatusAsync(
                    tenantId,
                    appointmentId,
                    request.Status,
                    request.AuditReason ?? string.Empty,
                    request.RequestedBy);
                return entity is null ? Results.NotFound() : Results.Ok(entity);
            }
            catch (ArgumentException error)
            {
                return Results.BadRequest(new { error = error.Message });
            }
        });

        // Đọc timeline audit đổi trạng thái của một lịch hẹn trong đúng tenant Clinic Admin.
        group.MapGet("/{appointmentId:guid}/status-audit", async (Guid tenantId, Guid appointmentId, int? limit, BookingHandler handler) =>
        {
            try
            {
                var items = await handler.ListAppointmentStatusAuditAsync(tenantId, appointmentId, limit);
                return Results.Ok(new { items, total = items.Count });
            }
            catch (ArgumentException error)
            {
                return Results.BadRequest(new { error = error.Message });
            }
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

        // Đọc action rating/rebook intent đã lưu cho patient portal; provider workflow vẫn là slice sau.
        patientPortalGroup.MapGet("/actions", async (Guid tenantId, Guid patientId, int? limit, BookingHandler handler) =>
        {
            var items = await handler.ListPatientAppointmentActionsAsync(tenantId, patientId, limit ?? 20);
            return Results.Ok(new
            {
                items = items.Select(PatientAppointmentActionResponse.FromEntry).ToArray(),
                total = items.Count
            });
        });

        // Ghi action rating/rebook intent trong đúng tenant/bệnh nhân/lịch hẹn.
        patientPortalGroup.MapPost("/{appointmentId:guid}/actions", async (
            Guid tenantId,
            Guid patientId,
            Guid appointmentId,
            RegisterPatientAppointmentActionRequest request,
            BookingHandler handler) =>
        {
            try
            {
                var item = await handler.RegisterPatientAppointmentActionAsync(
                    tenantId,
                    patientId,
                    appointmentId,
                    request.ActionType,
                    request.RatingScore,
                    request.Detail,
                    request.AuditReason);
                return item is null
                    ? Results.NotFound()
                    : Results.Accepted(
                        $"/api/tenants/{tenantId}/patients/{patientId}/appointments/actions/{item.Id}",
                        PatientAppointmentActionResponse.FromEntry(item));
            }
            catch (ArgumentException error)
            {
                return Results.BadRequest(new { error = error.Message });
            }
        });

        // Đọc yêu cầu rebook/giữ slot provider-free; workflow đặt lịch thật thuộc slice sau.
        patientPortalGroup.MapGet("/rebook-requests", async (Guid tenantId, Guid patientId, int? limit, BookingHandler handler) =>
        {
            var items = await handler.ListPatientAppointmentRebookRequestsAsync(tenantId, patientId, limit ?? 20);
            return Results.Ok(new
            {
                items = items.Select(PatientAppointmentRebookRequestResponse.FromEntry).ToArray(),
                total = items.Count
            });
        });

        // Ghi yêu cầu rebook/giữ slot trong đúng tenant/bệnh nhân/lịch hẹn gốc.
        patientPortalGroup.MapPost("/{appointmentId:guid}/rebook-requests", async (
            Guid tenantId,
            Guid patientId,
            Guid appointmentId,
            RegisterPatientAppointmentRebookRequest request,
            BookingHandler handler) =>
        {
            try
            {
                var item = await handler.RegisterPatientAppointmentRebookRequestAsync(
                    tenantId,
                    patientId,
                    appointmentId,
                    request.RequestedDate,
                    request.PreferredStartTime,
                    request.PreferredEndTime,
                    request.PreferredDoctorName,
                    request.PreferredServiceName,
                    request.Note,
                    request.AuditReason);
                return item is null
                    ? Results.NotFound()
                    : Results.Accepted(
                        $"/api/tenants/{tenantId}/patients/{patientId}/appointments/rebook-requests/{item.Id}",
                        PatientAppointmentRebookRequestResponse.FromEntry(item));
            }
            catch (ArgumentException error)
            {
                return Results.BadRequest(new { error = error.Message });
            }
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
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (!allowPlaceholderHeaders)
        {
            if (!userContext.IsAuthenticated || userContext.Roles.Count == 0)
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Authenticated JWT is required for tenant Booking endpoints.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication required"));
            }

            if (userContext.HasRole(RoleNames.Patient) || !userContext.HasRole(RoleNames.ClinicAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Clinic Admin role is required for tenant Booking endpoints.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Clinic role required"));
            }

            return next(context);
        }

        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(clinicRoleHeader);
        var headerIsClinicAdmin = IsClinicAdminRole(clinicRoleHeader);
        var isPatientRole = userContext.HasRole(RoleNames.Patient)
            || string.Equals(clinicRoleHeader?.Trim(), RoleNames.Patient, StringComparison.OrdinalIgnoreCase)
            || string.Equals(ownerRoleHeader?.Trim(), RoleNames.Patient, StringComparison.OrdinalIgnoreCase);

        if (isPatientRole
            || (headerHasRole && !headerIsClinicAdmin)
            || (!string.IsNullOrWhiteSpace(ownerRoleHeader) && !IsClinicAdminRole(ownerRoleHeader))
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.ClinicAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Clinic Admin role is required for tenant Booking endpoints.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Clinic role required"));
        }

        return next(context);
    }

    private static ValueTask<object?> RequireClinicAdminOrMatchingPatientAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (!allowPlaceholderHeaders)
        {
            if (!userContext.IsAuthenticated || userContext.Roles.Count == 0)
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Authenticated JWT is required for tenant Booking endpoints.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication required"));
            }

            if (userContext.HasRole(RoleNames.Patient))
            {
                var routePatientRaw = httpContext.Request.RouteValues["patientId"]?.ToString();
                var claimPatientRaw = ExtractPatientIdClaim(httpContext);
                if (!Guid.TryParse(routePatientRaw, out var routePatientId)
                    || !Guid.TryParse(claimPatientRaw, out var claimPatientId)
                    || routePatientId == Guid.Empty
                    || claimPatientId == Guid.Empty
                    || routePatientId != claimPatientId)
                {
                    return ValueTask.FromResult<object?>(HttpResults.Problem(
                        detail: "Patient token does not match the requested patient scope.",
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "Patient scope mismatch"));
                }

                return next(context);
            }

            return RequireClinicAdminWhenRoleIsPresentAsync(context, next);
        }

        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var isPatientHeader = string.Equals(clinicRoleHeader?.Trim(), RoleNames.Patient, StringComparison.OrdinalIgnoreCase);

        if (userContext.HasRole(RoleNames.Patient) || isPatientHeader)
        {
            if (!string.IsNullOrWhiteSpace(clinicRoleHeader) && !isPatientHeader)
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Patient role cannot spoof Clinic Admin header.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Patient role conflict"));
            }

            if (!string.IsNullOrWhiteSpace(ownerRoleHeader))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Owner role header is not allowed for patient portal routes.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Patient role conflict"));
            }

            var routePatientRaw = httpContext.Request.RouteValues["patientId"]?.ToString();
            var claimPatientRaw = ExtractPatientIdClaim(httpContext);
            if (!Guid.TryParse(routePatientRaw, out var routePatientId)
                || !Guid.TryParse(claimPatientRaw, out var claimPatientId)
                || routePatientId == Guid.Empty
                || claimPatientId == Guid.Empty
                || routePatientId != claimPatientId)
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Patient token does not match the requested patient scope.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Patient scope mismatch"));
            }

            return next(context);
        }

        return RequireClinicAdminWhenRoleIsPresentAsync(context, next);
    }

    private static string? ExtractPatientIdClaim(HttpContext httpContext)
    {
        var fromPrincipal = httpContext.User.FindFirst("patient_id")?.Value;
        if (!string.IsNullOrWhiteSpace(fromPrincipal))
        {
            return fromPrincipal.Trim();
        }

        if (ClinicJwtValidationPolicy.Resolve(httpContext).Enabled)
        {
            return null;
        }

        var authorization = httpContext.Request.Headers.Authorization.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authorization)
            || !authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authorization["Bearer ".Length..].Trim();
        var parts = token.Split('.');
        if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[1]))
        {
            return null;
        }

        try
        {
            var base64 = parts[1].Replace('-', '+').Replace('_', '/');
            base64 = (base64.Length % 4) switch
            {
                0 => base64,
                2 => base64 + "==",
                3 => base64 + "=",
                _ => throw new FormatException("Invalid base64url payload length.")
            };

            using var payload = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(base64)));
            if (payload.RootElement.ValueKind == JsonValueKind.Object
                && payload.RootElement.TryGetProperty("patient_id", out var patientElement)
                && patientElement.ValueKind == JsonValueKind.String)
            {
                return patientElement.GetString()?.Trim();
            }
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        {
            return null;
        }

        return null;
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
public sealed record UpdateStatusRequest(string Status, string? AuditReason = null, string? RequestedBy = null);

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

/// <summary>
/// Request ghi nhận action rating/rebook intent của bệnh nhân trên một lịch hẹn patient portal.
/// </summary>
/// <param name="ActionType">Loại action cần ghi, hiện hỗ trợ rating hoặc rebook.</param>
/// <param name="RatingScore">Điểm đánh giá 1..5 khi action là rating.</param>
/// <param name="Detail">Bối cảnh ngắn từ UI để hỗ trợ vận hành.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi ghi action liên quan dữ liệu bệnh nhân.</param>
public sealed record RegisterPatientAppointmentActionRequest(
    string ActionType,
    int? RatingScore,
    string? Detail,
    string AuditReason);

/// <summary>
/// Response action rating/rebook intent của bệnh nhân đã được tenant/patient-scope.
/// </summary>
/// <param name="Id">ID action đã lưu.</param>
/// <param name="TenantId">Tenant sở hữu bệnh nhân và lịch hẹn.</param>
/// <param name="PatientId">Bệnh nhân phát sinh action.</param>
/// <param name="AppointmentId">Lịch hẹn mà action gắn vào.</param>
/// <param name="ActionType">Loại action đã ghi.</param>
/// <param name="RatingScore">Điểm đánh giá nếu action là rating.</param>
/// <param name="Detail">Bối cảnh ngắn của action.</param>
/// <param name="AuditReason">Lý do audit đã lưu cùng action.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo action theo UTC.</param>
public sealed record PatientAppointmentActionResponse(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    Guid AppointmentId,
    string ActionType,
    int? RatingScore,
    string Detail,
    string AuditReason,
    DateTime CreatedAtUtc)
{
    /// <summary>
    /// Chuyển action entry nội bộ sang response contract trả qua HTTP.
    /// </summary>
    /// <param name="entry">Action entry đã đọc từ Application/Repository.</param>
    /// <returns>Response contract tương ứng để serialize cho client.</returns>
    public static PatientAppointmentActionResponse FromEntry(PatientAppointmentActionEntry entry) => new(
        entry.Id,
        entry.TenantId,
        entry.PatientId,
        entry.AppointmentId,
        entry.ActionType,
        entry.RatingScore,
        entry.Detail,
        entry.AuditReason,
        entry.CreatedAtUtc);
}

/// <summary>
/// Request ghi nhận yêu cầu rebook/giữ slot provider-free của bệnh nhân.
/// </summary>
/// <param name="RequestedDate">Ngày mong muốn nếu bệnh nhân đã chọn.</param>
/// <param name="PreferredStartTime">Giờ bắt đầu mong muốn nếu bệnh nhân đã chọn slot.</param>
/// <param name="PreferredEndTime">Giờ kết thúc mong muốn nếu bệnh nhân đã chọn slot.</param>
/// <param name="PreferredDoctorName">Tên bác sĩ mong muốn do UI gửi, nếu có.</param>
/// <param name="PreferredServiceName">Tên dịch vụ mong muốn do UI gửi, nếu có.</param>
/// <param name="Note">Ghi chú ngắn của bệnh nhân/CSKH.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi ghi workflow rebook.</param>
public sealed record RegisterPatientAppointmentRebookRequest(
    DateOnly? RequestedDate,
    TimeOnly? PreferredStartTime,
    TimeOnly? PreferredEndTime,
    string? PreferredDoctorName,
    string? PreferredServiceName,
    string? Note,
    string AuditReason);

/// <summary>
/// Response yêu cầu rebook/giữ slot provider-free đã được tenant/patient-scope.
/// </summary>
/// <param name="Id">ID yêu cầu đã lưu.</param>
/// <param name="TenantId">Tenant sở hữu bệnh nhân và lịch hẹn gốc.</param>
/// <param name="PatientId">Bệnh nhân tạo yêu cầu rebook.</param>
/// <param name="SourceAppointmentId">Lịch hẹn gốc mà bệnh nhân muốn đặt lại.</param>
/// <param name="RequestedDate">Ngày mong muốn nếu bệnh nhân đã chọn.</param>
/// <param name="PreferredStartTime">Giờ bắt đầu mong muốn nếu bệnh nhân đã chọn slot.</param>
/// <param name="PreferredEndTime">Giờ kết thúc mong muốn nếu bệnh nhân đã chọn slot.</param>
/// <param name="PreferredDoctorName">Tên bác sĩ mong muốn do UI gửi, nếu có.</param>
/// <param name="PreferredServiceName">Tên dịch vụ mong muốn do UI gửi, nếu có.</param>
/// <param name="Note">Ghi chú ngắn của yêu cầu.</param>
/// <param name="Status">Trạng thái workflow provider-free.</param>
/// <param name="SlotHoldExpiresAtUtc">Thời điểm hết hạn giữ slot tạm nếu có đủ ngày/giờ.</param>
/// <param name="AuditReason">Lý do audit đã lưu cùng workflow.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo yêu cầu theo UTC.</param>
/// <param name="UpdatedAtUtc">Thời điểm cập nhật yêu cầu theo UTC.</param>
public sealed record PatientAppointmentRebookRequestResponse(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    Guid SourceAppointmentId,
    DateOnly? RequestedDate,
    TimeOnly? PreferredStartTime,
    TimeOnly? PreferredEndTime,
    string PreferredDoctorName,
    string PreferredServiceName,
    string Note,
    string Status,
    DateTime? SlotHoldExpiresAtUtc,
    string AuditReason,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    /// <summary>
    /// Chuyển entry rebook nội bộ sang response contract trả qua HTTP.
    /// </summary>
    /// <param name="entry">Entry rebook đã đọc từ Application/Repository.</param>
    /// <returns>Response contract tương ứng để serialize cho client.</returns>
    public static PatientAppointmentRebookRequestResponse FromEntry(PatientAppointmentRebookRequestEntry entry) => new(
        entry.Id,
        entry.TenantId,
        entry.PatientId,
        entry.SourceAppointmentId,
        entry.RequestedDate,
        entry.PreferredStartTime,
        entry.PreferredEndTime,
        entry.PreferredDoctorName,
        entry.PreferredServiceName,
        entry.Note,
        entry.Status,
        entry.SlotHoldExpiresAtUtc,
        entry.AuditReason,
        entry.CreatedAtUtc,
        entry.UpdatedAtUtc);
}
