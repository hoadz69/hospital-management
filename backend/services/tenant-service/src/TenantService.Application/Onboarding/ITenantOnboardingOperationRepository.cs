using ClinicSaaS.Contracts.Tenancy;

namespace TenantService.Application.Onboarding;

/// <summary>
/// Port persistence cho operation-intent onboarding cua Owner Admin.
/// </summary>
public interface ITenantOnboardingOperationRepository
{
    /// <summary>
    /// Ghi operation-intent onboarding moi vao Tenant Service.
    /// </summary>
    /// <param name="operation">Payload operation da duoc Application validate.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Operation vua duoc persist.</returns>
    Task<TenantOnboardingOperationResponse> CreateAsync(
        TenantOnboardingOperationCreateModel operation,
        CancellationToken cancellationToken);

    /// <summary>
    /// Doc cac operation-intent onboarding cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant can doc operation-intents.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Danh sach operation cua tenant.</returns>
    Task<IReadOnlyCollection<TenantOnboardingOperationResponse>> ListAsync(
        Guid tenantId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Claim operation template-apply tiếp theo để worker xử lý, bao gồm item processing quá lease.
    /// </summary>
    /// <param name="processingLease">Thời gian tối đa một operation được giữ ở trạng thái processing trước khi claim lại.</param>
    /// <param name="cancellationToken">Token hủy thao tác claim.</param>
    /// <returns>Operation template-apply đã claim hoặc null nếu chưa có việc.</returns>
    Task<TenantOnboardingTemplateApplyWorkItem?> ClaimNextTemplateApplyAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken);

    /// <summary>
    /// Claim operation custom-domain tiếp theo để worker ghi domain registry, bao gồm item processing quá lease.
    /// </summary>
    /// <param name="processingLease">Thời gian tối đa một operation được giữ ở trạng thái processing trước khi claim lại.</param>
    /// <param name="cancellationToken">Token hủy thao tác claim.</param>
    /// <returns>Operation custom-domain đã claim hoặc null nếu chưa có việc.</returns>
    Task<TenantOnboardingCustomDomainWorkItem?> ClaimNextCustomDomainAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken);

    /// <summary>
    /// Claim operation logo-upload tiếp theo để worker đồng bộ metadata logo, bao gồm item processing quá lease.
    /// </summary>
    /// <param name="processingLease">Thời gian tối đa một operation được giữ ở trạng thái processing trước khi claim lại.</param>
    /// <param name="cancellationToken">Token hủy thao tác claim.</param>
    /// <returns>Operation logo-upload đã claim hoặc null nếu chưa có việc.</returns>
    Task<TenantOnboardingLogoMetadataWorkItem?> ClaimNextLogoUploadAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken);

    /// <summary>
    /// Claim operation admin-invite tiếp theo để worker gọi Identity Service, bao gồm item processing quá lease.
    /// </summary>
    /// <param name="processingLease">Thời gian tối đa một operation được giữ ở trạng thái processing trước khi claim lại.</param>
    /// <param name="cancellationToken">Token hủy thao tác claim.</param>
    /// <returns>Operation admin-invite đã claim hoặc null nếu chưa có việc.</returns>
    Task<TenantOnboardingAdminInviteWorkItem?> ClaimNextAdminInviteAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đánh dấu operation onboarding đã hoàn tất sau khi side-effect thành công.
    /// </summary>
    /// <param name="operationId">Operation-intent cần chuyển sang completed.</param>
    /// <param name="cancellationToken">Token hủy thao tác cập nhật.</param>
    /// <returns>Task hoàn tất khi trạng thái đã được cập nhật.</returns>
    Task MarkCompletedAsync(Guid operationId, CancellationToken cancellationToken);

    /// <summary>
    /// Đánh dấu operation onboarding thất bại với metadata lỗi đã được làm sạch.
    /// </summary>
    /// <param name="operationId">Operation-intent cần chuyển sang failed.</param>
    /// <param name="errorCode">Mã lỗi an toàn, không chứa secret/raw stack trace.</param>
    /// <param name="errorMessage">Thông điệp lỗi an toàn cho audit/operator.</param>
    /// <param name="cancellationToken">Token hủy thao tác cập nhật.</param>
    /// <returns>Task hoàn tất khi trạng thái đã được cập nhật.</returns>
    Task MarkFailedAsync(
        Guid operationId,
        string errorCode,
        string errorMessage,
        CancellationToken cancellationToken);
}

/// <summary>
/// Model noi bo Application de tao operation-intent onboarding da validate.
/// </summary>
/// <param name="TenantId">Tenant so huu operation.</param>
/// <param name="OperationType">Loai operation onboarding.</param>
/// <param name="TemplateId">Template can ap dung neu co.</param>
/// <param name="LogoFileName">Ten file logo can intake neu co.</param>
/// <param name="CustomDomainName">Domain rieng can dang ky neu co.</param>
/// <param name="InviteEmail">Email Clinic Admin can moi neu co.</param>
/// <param name="RequestedBy">Actor tao operation.</param>
/// <param name="Reason">Ly do nghiep vu.</param>
public sealed record TenantOnboardingOperationCreateModel(
    Guid TenantId,
    string OperationType,
    string? TemplateId,
    string? LogoFileName,
    string? CustomDomainName,
    string? InviteEmail,
    string RequestedBy,
    string Reason);
