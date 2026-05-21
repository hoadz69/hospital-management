namespace CatalogService.Domain.Entities;

/// <summary>
/// Lich lam viec theo thu trong tuan cua mot nhan su trong tenant.
/// </summary>
public sealed class StaffWorkScheduleEntity
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid StaffId { get; set; }
    public int DayOfWeek { get; set; }
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
