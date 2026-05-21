namespace TenantService.Application.Onboarding;

/// <summary>
/// Work item nội bộ để Tenant Service worker đăng ký custom domain từ onboarding operation-intent.
/// </summary>
/// <param name="OperationId">Operation-intent đang được claim để cập nhật trạng thái.</param>
/// <param name="TenantId">Tenant nhận custom domain.</param>
/// <param name="CustomDomainName">Tên domain riêng cần ghi vào registry tenant.</param>
/// <param name="RequestedBy">Actor Owner Admin tạo operation-intent.</param>
/// <param name="Reason">Lý do audit khi Owner Admin yêu cầu custom domain.</param>
public sealed record TenantOnboardingCustomDomainWorkItem(
    Guid OperationId,
    Guid TenantId,
    string CustomDomainName,
    string RequestedBy,
    string Reason);

/// <summary>
/// Kết quả đăng ký custom domain, chỉ chứa thông tin an toàn để persist vào metadata operation.
/// </summary>
/// <param name="IsSuccess">Cho biết custom domain đã được registry chấp nhận hay chưa.</param>
/// <param name="ErrorCode">Mã lỗi an toàn nếu registry từ chối hoặc client gặp lỗi.</param>
/// <param name="ErrorMessage">Thông điệp lỗi an toàn, không chứa secret/header/raw stack trace.</param>
public sealed record OnboardingCustomDomainClientResult(
    bool IsSuccess,
    string? ErrorCode,
    string? ErrorMessage)
{
    /// <summary>
    /// Tạo kết quả thành công sau khi custom domain được ghi vào registry.
    /// </summary>
    /// <returns>Kết quả client thành công.</returns>
    public static OnboardingCustomDomainClientResult Success()
    {
        return new OnboardingCustomDomainClientResult(true, null, null);
    }

    /// <summary>
    /// Tạo kết quả lỗi đã làm sạch trước khi persist vào metadata operation.
    /// </summary>
    /// <param name="errorCode">Mã lỗi ngắn, không chứa dữ liệu nhạy cảm.</param>
    /// <param name="errorMessage">Thông điệp lỗi an toàn cho audit/operator.</param>
    /// <returns>Kết quả client thất bại.</returns>
    public static OnboardingCustomDomainClientResult Failure(string errorCode, string errorMessage)
    {
        return new OnboardingCustomDomainClientResult(false, errorCode, errorMessage);
    }
}

/// <summary>
/// Port application để đăng ký custom domain từ onboarding worker.
/// </summary>
public interface IOnboardingCustomDomainClient
{
    /// <summary>
    /// Đăng ký custom domain cho tenant từ operation-intent đã claim.
    /// </summary>
    /// <param name="item">Operation custom-domain đang xử lý.</param>
    /// <param name="cancellationToken">Token hủy thao tác outbound hoặc registry.</param>
    /// <returns>Kết quả an toàn cho biết operation nên completed hay failed.</returns>
    Task<OnboardingCustomDomainClientResult> RegisterCustomDomainAsync(
        TenantOnboardingCustomDomainWorkItem item,
        CancellationToken cancellationToken);
}
