namespace TenantService.Application.Onboarding;

/// <summary>
/// Work item nội bộ để Tenant Service worker tạo Clinic Admin invite qua Identity Service.
/// </summary>
/// <param name="OperationId">Operation-intent đang được claim để cập nhật trạng thái.</param>
/// <param name="TenantId">Tenant nhận Clinic Admin invite.</param>
/// <param name="InviteEmail">Email Clinic Admin cần mời.</param>
/// <param name="RequestedBy">Actor Owner Admin tạo operation-intent.</param>
/// <param name="Reason">Lý do audit dùng khi gọi Identity invite contract.</param>
public sealed record TenantOnboardingAdminInviteWorkItem(
    Guid OperationId,
    Guid TenantId,
    string InviteEmail,
    string RequestedBy,
    string Reason);

/// <summary>
/// Kết quả client gọi Identity Service invite contract, chỉ chứa thông tin an toàn để persist.
/// </summary>
/// <param name="IsSuccess">Cho biết Identity Service đã chấp nhận lời mời hay chưa.</param>
/// <param name="ErrorCode">Mã lỗi an toàn nếu Identity Service từ chối hoặc client gặp lỗi.</param>
/// <param name="ErrorMessage">Thông điệp lỗi an toàn, không chứa secret/header/raw stack trace.</param>
public sealed record OnboardingAdminInviteClientResult(
    bool IsSuccess,
    string? ErrorCode,
    string? ErrorMessage)
{
    /// <summary>
    /// Tạo kết quả thành công sau khi Identity Service chấp nhận lời mời.
    /// </summary>
    /// <returns>Kết quả client thành công.</returns>
    public static OnboardingAdminInviteClientResult Success()
    {
        return new OnboardingAdminInviteClientResult(true, null, null);
    }

    /// <summary>
    /// Tạo kết quả lỗi đã được làm sạch trước khi persist vào metadata operation.
    /// </summary>
    /// <param name="errorCode">Mã lỗi ngắn, không chứa dữ liệu nhạy cảm.</param>
    /// <param name="errorMessage">Thông điệp lỗi an toàn cho audit/operator.</param>
    /// <returns>Kết quả client thất bại.</returns>
    public static OnboardingAdminInviteClientResult Failure(string errorCode, string errorMessage)
    {
        return new OnboardingAdminInviteClientResult(false, errorCode, errorMessage);
    }
}

/// <summary>
/// Port application để gọi Identity Service Clinic Admin invite contract từ onboarding worker.
/// </summary>
public interface IOnboardingAdminInviteClient
{
    /// <summary>
    /// Gọi Identity Service để tạo Clinic Admin invite từ operation-intent đã claim.
    /// </summary>
    /// <param name="item">Operation admin-invite đang xử lý.</param>
    /// <param name="cancellationToken">Token hủy request outbound.</param>
    /// <returns>Kết quả an toàn cho biết operation nên completed hay failed.</returns>
    Task<OnboardingAdminInviteClientResult> CreateInviteAsync(
        TenantOnboardingAdminInviteWorkItem item,
        CancellationToken cancellationToken);
}
