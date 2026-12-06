namespace ClinicSaaS.Contracts.Reports;

/// <summary>
/// Tập chỉ số KPI tổng quan trong ngày/tuần của bảng điều khiển phòng khám.
/// </summary>
/// <param name="TodayAppointments">Tổng số lịch hẹn trong ngày hôm nay của tenant.</param>
/// <param name="PendingAppointments">Số lịch hẹn đang chờ xác nhận hoặc chờ khám (confirmed/waiting).</param>
/// <param name="RevenueTodayVnd">Tổng doanh thu thực thu trong ngày hôm nay tính bằng VND.</param>
/// <param name="NoShowRatePercent">Tỷ lệ khách không đến khám tính theo phần trăm.</param>
/// <param name="NewPatientsThisWeek">Số bệnh nhân mới đăng ký trong 7 ngày gần nhất.</param>
/// <param name="ActiveDoctors">Số bác sĩ đang hoạt động trong danh sách nhân sự.</param>
/// <param name="TotalDoctors">Tổng số bác sĩ thuộc phòng khám.</param>
public sealed record DashboardKpiSummaryDto(
    int TodayAppointments,
    int PendingAppointments,
    long RevenueTodayVnd,
    double NoShowRatePercent,
    int NewPatientsThisWeek,
    int ActiveDoctors,
    int TotalDoctors);

/// <summary>
/// Một khung giờ lịch hẹn trong timeline ngày hôm nay trên Dashboard Clinic Admin.
/// </summary>
/// <param name="AppointmentId">Định danh lịch hẹn.</param>
/// <param name="Time">Giờ bắt đầu hiển thị trên timeline, ví dụ 08:30.</param>
/// <param name="EndTime">Giờ kết thúc dự kiến nếu có.</param>
/// <param name="PatientName">Tên bệnh nhân đặt lịch.</param>
/// <param name="DoctorName">Tên bác sĩ phụ trách.</param>
/// <param name="ServiceName">Tên dịch vụ khám.</param>
/// <param name="Status">Trạng thái lịch hẹn gốc từ Booking Service.</param>
/// <param name="Tone">Tone hiển thị gợi ý cho UI: confirmed, checkedIn, pending hoặc noShow.</param>
/// <param name="Summary">Chuỗi tóm tắt hiển thị trên thẻ timeline.</param>
public sealed record DashboardTimelineSlotDto(
    Guid AppointmentId,
    string Time,
    string? EndTime,
    string PatientName,
    string DoctorName,
    string ServiceName,
    string Status,
    string Tone,
    string Summary);

/// <summary>
/// Thông tin tóm tắt bệnh nhân đăng ký gần đây hiển thị trên Dashboard Clinic Admin.
/// </summary>
/// <param name="PatientId">Định danh bệnh nhân.</param>
/// <param name="FullName">Họ và tên bệnh nhân.</param>
/// <param name="Phone">Số điện thoại liên hệ nếu có.</param>
/// <param name="RegisteredDate">Ngày đăng ký định dạng hiển thị ngắn.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo hồ sơ bệnh nhân theo UTC.</param>
public sealed record DashboardRecentPatientDto(
    Guid PatientId,
    string FullName,
    string? Phone,
    string RegisteredDate,
    DateTimeOffset CreatedAtUtc);

/// <summary>
/// Response tổng hợp KPI, timeline lịch hẹn hôm nay và bệnh nhân mới cho Dashboard Clinic Admin.
/// </summary>
/// <param name="TenantId">Tenant sở hữu dữ liệu dashboard.</param>
/// <param name="Date">Ngày thống kê dữ liệu dashboard.</param>
/// <param name="Kpis">Bộ chỉ số KPI tổng quan của phòng khám.</param>
/// <param name="TimelineSlots">Danh sách lịch hẹn hôm nay sắp xếp theo giờ bắt đầu.</param>
/// <param name="RecentPatients">Tối đa 6 bệnh nhân đăng ký gần nhất.</param>
/// <param name="Source">Nguồn dữ liệu trả về, ví dụ postgresql-live.</param>
/// <param name="GeneratedAtUtc">Thời điểm tổng hợp snapshot dashboard theo UTC.</param>
public sealed record DashboardOverviewResponse(
    Guid TenantId,
    DateOnly Date,
    DashboardKpiSummaryDto Kpis,
    IReadOnlyList<DashboardTimelineSlotDto> TimelineSlots,
    IReadOnlyList<DashboardRecentPatientDto> RecentPatients,
    string Source,
    DateTimeOffset GeneratedAtUtc);
