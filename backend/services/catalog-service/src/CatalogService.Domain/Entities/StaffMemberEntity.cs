namespace CatalogService.Domain.Entities;

/// <summary>
/// Nhan su phong kham (bac si, dieu duong, ky thuat vien, le tan...) trong mot tenant.
/// </summary>
public sealed class StaffMemberEntity
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string Status { get; set; } = "active";
    public IReadOnlyList<StaffWorkScheduleEntity> Schedule { get; set; } = [];
    public IReadOnlyList<Guid> AssignedServices { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
