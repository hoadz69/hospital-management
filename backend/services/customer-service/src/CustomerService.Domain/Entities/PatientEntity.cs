namespace CustomerService.Domain.Entities;

/// <summary>
/// Ho so benh nhan/khach hang cua phong kham trong mot tenant.
/// </summary>
public sealed class PatientEntity
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Gender { get; set; } = "other";
    public DateOnly DateOfBirth { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Status { get; set; } = "active";
    public DateTime? LastVisit { get; set; }
    public int TotalVisits { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
