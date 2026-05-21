namespace ClinicSaaS.Contracts.Tenancy;

/// <summary>
/// Request tao operation-intent onboarding tu Owner Admin.
/// </summary>
/// <param name="TemplateId">Template can ap dung neu operation la template apply.</param>
/// <param name="LogoFileName">Ten file logo can intake neu operation la logo upload metadata.</param>
/// <param name="CustomDomainName">Domain rieng can dang ky neu operation la custom domain.</param>
/// <param name="InviteEmail">Email Clinic Admin can moi neu operation la admin invite.</param>
/// <param name="Reason">Ly do thao tac onboarding do Owner Admin cung cap.</param>
/// <param name="RequestedBy">Nguoi hoac tai khoan Owner Admin yeu cau thao tac.</param>
public sealed record TenantOnboardingOperationRequest(
    string? TemplateId,
    string? LogoFileName,
    string? CustomDomainName,
    string? InviteEmail,
    string Reason,
    string RequestedBy);

/// <summary>
/// Response sau khi Tenant Service ghi nhan operation-intent onboarding.
/// </summary>
/// <param name="OperationId">Dinh danh operation-intent trong Tenant Service.</param>
/// <param name="TenantId">Tenant so huu operation-intent.</param>
/// <param name="OperationType">Loai operation: template-apply, logo-upload, custom-domain, admin-invite.</param>
/// <param name="Status">Trang thai hien tai cua operation-intent.</param>
/// <param name="TemplateId">Template can ap dung neu co.</param>
/// <param name="LogoFileName">Ten file logo can intake neu co.</param>
/// <param name="CustomDomainName">Domain rieng can dang ky neu co.</param>
/// <param name="InviteEmail">Email Clinic Admin can moi neu co.</param>
/// <param name="RequestedBy">Actor Owner Admin da tao operation-intent.</param>
/// <param name="Reason">Ly do nghiep vu cua operation-intent.</param>
/// <param name="CreatedAtUtc">Thoi diem tao operation-intent theo UTC.</param>
public sealed record TenantOnboardingOperationResponse(
    Guid OperationId,
    Guid TenantId,
    string OperationType,
    string Status,
    string? TemplateId,
    string? LogoFileName,
    string? CustomDomainName,
    string? InviteEmail,
    string RequestedBy,
    string Reason,
    DateTimeOffset CreatedAtUtc);

/// <summary>
/// Danh sach operation-intent onboarding cua mot tenant.
/// </summary>
/// <param name="TenantId">Tenant duoc truy van operation-intents.</param>
/// <param name="Items">Cac operation-intent da ghi nhan cho tenant.</param>
public sealed record TenantOnboardingOperationListResponse(
    Guid TenantId,
    IReadOnlyCollection<TenantOnboardingOperationResponse> Items);
