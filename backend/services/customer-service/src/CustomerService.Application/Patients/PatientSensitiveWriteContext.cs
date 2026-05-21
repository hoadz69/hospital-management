namespace CustomerService.Application.Patients;

/// <summary>
/// Ngữ cảnh bắt buộc khi ghi field PII của bệnh nhân để repository tạo audit log.
/// </summary>
/// <param name="Operation">Mã thao tác nghiệp vụ, ví dụ `medical-background.update`.</param>
/// <param name="FieldKeys">Danh sách field PII bị ghi trong thao tác này.</param>
/// <param name="AuditReason">Lý do audit do caller gửi lên, bắt buộc không rỗng.</param>
/// <param name="ActorId">Định danh user/actor thực hiện nếu auth context cung cấp.</param>
/// <param name="CorrelationId">Correlation id nối request qua Gateway và Customer Service.</param>
public sealed record PatientSensitiveWriteContext(
    string Operation,
    IReadOnlyCollection<string> FieldKeys,
    string AuditReason,
    string? ActorId,
    string? CorrelationId);
