namespace BookingService.Domain.Entities;

/// <summary>
/// Lich hen kham benh cua benh nhan trong mot tenant.
/// Lien ket voi dich vu (serviceId) va nhan su (staffId) tu Catalog Service.
/// </summary>
public sealed class AppointmentEntity
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientPhone { get; set; } = string.Empty;
    public Guid ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public Guid StaffId { get; set; }
    public string StaffName { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string Status { get; set; } = "confirmed";
    public string Source { get; set; } = "online";
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
