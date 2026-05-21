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
