namespace CustomerService.Application.Patients;

/// <summary>
/// Mã hóa và giải mã field PII trong hồ sơ bệnh nhân trước khi lưu xuống persistence.
/// </summary>
public interface IPatientFieldProtector
{
    /// <summary>
    /// Mã hóa giá trị field nhạy cảm trước khi ghi database.
    /// </summary>
    /// <param name="value">Giá trị rõ cần bảo vệ; chuỗi rỗng giữ nguyên.</param>
    /// <returns>Giá trị đã mã hóa hoặc chuỗi rỗng nếu input rỗng.</returns>
    string Protect(string value);

    /// <summary>
    /// Giải mã giá trị field nhạy cảm khi đọc từ database.
    /// </summary>
    /// <param name="value">Giá trị database có thể là ciphertext mới hoặc plaintext legacy.</param>
    /// <returns>Plaintext để Application/API xử lý.</returns>
    string Unprotect(string value);
}
