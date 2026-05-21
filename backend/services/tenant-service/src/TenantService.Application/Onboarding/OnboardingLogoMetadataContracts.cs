namespace TenantService.Application.Onboarding;

/// <summary>
/// Work item nội bộ để Tenant Service worker đồng bộ logo metadata từ onboarding operation-intent.
/// </summary>
/// <param name="OperationId">Operation-intent đang được claim để cập nhật trạng thái.</param>
/// <param name="TenantId">Tenant nhận logo metadata.</param>
/// <param name="LogoFileName">Tên file logo đã được Owner Admin khai báo trong onboarding.</param>
/// <param name="RequestedBy">Actor Owner Admin tạo operation-intent.</param>
/// <param name="Reason">Lý do audit khi Owner Admin yêu cầu logo metadata.</param>
public sealed record TenantOnboardingLogoMetadataWorkItem(
    Guid OperationId,
    Guid TenantId,
    string LogoFileName,
    string RequestedBy,
    string Reason);

/// <summary>
/// Kết quả đồng bộ logo metadata, chỉ chứa thông tin an toàn để persist vào metadata operation.
/// </summary>
/// <param name="IsSuccess">Cho biết Website CMS đã chấp nhận logo metadata hay chưa.</param>
/// <param name="ErrorCode">Mã lỗi an toàn nếu Website CMS từ chối hoặc client gặp lỗi.</param>
/// <param name="ErrorMessage">Thông điệp lỗi an toàn, không chứa secret/header/raw stack trace.</param>
public sealed record OnboardingLogoMetadataClientResult(
    bool IsSuccess,
    string? ErrorCode,
    string? ErrorMessage)
{
    /// <summary>
    /// Tạo kết quả thành công sau khi logo metadata được đồng bộ.
    /// </summary>
    /// <returns>Kết quả client thành công.</returns>
    public static OnboardingLogoMetadataClientResult Success()
    {
        return new OnboardingLogoMetadataClientResult(true, null, null);
    }

    /// <summary>
    /// Tạo kết quả lỗi đã làm sạch trước khi persist vào metadata operation.
    /// </summary>
    /// <param name="errorCode">Mã lỗi ngắn, không chứa dữ liệu nhạy cảm.</param>
    /// <param name="errorMessage">Thông điệp lỗi an toàn cho audit/operator.</param>
    /// <returns>Kết quả client thất bại.</returns>
    public static OnboardingLogoMetadataClientResult Failure(string errorCode, string errorMessage)
    {
        return new OnboardingLogoMetadataClientResult(false, errorCode, errorMessage);
    }
}

/// <summary>
/// Port application để đồng bộ logo metadata từ onboarding worker.
/// </summary>
public interface IOnboardingLogoMetadataClient
{
    /// <summary>
    /// Đồng bộ logo metadata cho tenant từ operation-intent đã claim.
    /// </summary>
    /// <param name="item">Operation logo-upload đang xử lý.</param>
    /// <param name="cancellationToken">Token hủy thao tác outbound.</param>
    /// <returns>Kết quả an toàn cho biết operation nên completed hay failed.</returns>
    Task<OnboardingLogoMetadataClientResult> SyncLogoMetadataAsync(
        TenantOnboardingLogoMetadataWorkItem item,
        CancellationToken cancellationToken);
}
