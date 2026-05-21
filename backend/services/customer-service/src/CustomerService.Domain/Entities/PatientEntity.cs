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
    public string InsuranceProvider { get; set; } = string.Empty;
    public string InsurancePolicyCode { get; set; } = string.Empty;
    public DateOnly? InsuranceExpiresAt { get; set; }
    public string InsurancePlan { get; set; } = string.Empty;
    public string InsuranceVerifyStatus { get; set; } = string.Empty;
    public string EmergencyContactName { get; set; } = string.Empty;
    public string EmergencyContactRelationship { get; set; } = string.Empty;
    public string EmergencyContactPhone { get; set; } = string.Empty;
    public string MedicalHistoryChronic { get; set; } = string.Empty;
    public string MedicalHistorySurgeries { get; set; } = string.Empty;
    public string MedicalHistoryFamily { get; set; } = string.Empty;
    public string AllergyDrug { get; set; } = string.Empty;
    public string AllergyFood { get; set; } = string.Empty;
    public string AllergyEnvironmental { get; set; } = string.Empty;
    public DateTime? LastVisit { get; set; }
    public int TotalVisits { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
