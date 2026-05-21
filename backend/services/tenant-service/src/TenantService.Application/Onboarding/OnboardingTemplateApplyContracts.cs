namespace TenantService.Application.Onboarding;

/// <summary>
/// Work item nội bộ để Tenant Service worker áp template cho tenant qua Template Service.
/// </summary>
/// <param name="OperationId">Operation-intent đang được claim để cập nhật trạng thái.</param>
/// <param name="TenantId">Tenant nhận template.</param>
/// <param name="TemplateId">Khóa template cần áp dụng.</param>
/// <param name="RequestedBy">Actor Owner Admin tạo operation-intent.</param>
/// <param name="Reason">Lý do audit dùng khi gọi Owner Template apply contract.</param>
public sealed record TenantOnboardingTemplateApplyWorkItem(
    Guid OperationId,
    Guid TenantId,
    string TemplateId,
    string RequestedBy,
    string Reason);

/// <summary>
/// Kết quả client gọi Template Service Owner apply contract, chỉ chứa thông tin an toàn để persist.
/// </summary>
/// <param name="IsSuccess">Cho biết Template Service đã chấp nhận yêu cầu apply hay chưa.</param>
/// <param name="ErrorCode">Mã lỗi an toàn nếu Template Service từ chối hoặc client gặp lỗi.</param>
/// <param name="ErrorMessage">Thông điệp lỗi an toàn, không chứa secret/header/raw stack trace.</param>
public sealed record OnboardingTemplateApplyClientResult(
    bool IsSuccess,
    string? ErrorCode,
    string? ErrorMessage)
{
    /// <summary>
    /// Tạo kết quả thành công sau khi Template Service chấp nhận apply template.
    /// </summary>
    /// <returns>Kết quả client thành công.</returns>
    public static OnboardingTemplateApplyClientResult Success()
    {
        return new OnboardingTemplateApplyClientResult(true, null, null);
    }

    /// <summary>
    /// Tạo kết quả lỗi đã được làm sạch trước khi persist vào metadata operation.
    /// </summary>
    /// <param name="errorCode">Mã lỗi ngắn, không chứa dữ liệu nhạy cảm.</param>
    /// <param name="errorMessage">Thông điệp lỗi an toàn cho audit/operator.</param>
    /// <returns>Kết quả client thất bại.</returns>
    public static OnboardingTemplateApplyClientResult Failure(string errorCode, string errorMessage)
    {
        return new OnboardingTemplateApplyClientResult(false, errorCode, errorMessage);
    }
}

/// <summary>
/// Port application để gọi Template Service Owner apply contract từ onboarding worker.
/// </summary>
public interface IOnboardingTemplateApplyClient
{
    /// <summary>
    /// Gọi Template Service để áp template cho tenant từ operation-intent đã claim.
    /// </summary>
    /// <param name="item">Operation template-apply đang xử lý.</param>
    /// <param name="cancellationToken">Token hủy request outbound.</param>
    /// <returns>Kết quả an toàn cho biết operation nên completed hay failed.</returns>
    Task<OnboardingTemplateApplyClientResult> ApplyTemplateAsync(
        TenantOnboardingTemplateApplyWorkItem item,
        CancellationToken cancellationToken);
}
