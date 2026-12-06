namespace IdentityService.Application.PatientAuth;

/// <summary>
/// Port liên kết tài khoản bệnh nhân với hồ sơ `customer.patients` trong Customer Service.
/// </summary>
public interface ICustomerPatientLinker
{
    /// <summary>
    /// Tìm hoặc tạo hồ sơ bệnh nhân theo `(tenantId, email)` và trả về `patientId`.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu bệnh nhân.</param>
    /// <param name="fullName">Họ tên đầy đủ của bệnh nhân.</param>
    /// <param name="email">Email dùng để tra cứu/liên kết.</param>
    /// <param name="phone">Số điện thoại liên hệ nếu có.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>`patientId` đã liên kết, hoặc null nếu dịch vụ liên kết không khả dụng.</returns>
    Task<Guid?> ResolvePatientIdAsync(
        Guid tenantId,
        string fullName,
        string email,
        string? phone,
        CancellationToken cancellationToken);
}
