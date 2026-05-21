using ClinicSaaS.Contracts.Domains;
using TenantService.Application.Domains;

namespace TenantService.Application.Onboarding;

/// <summary>
/// Client nội bộ ghi custom domain onboarding vào domain registry do Tenant Service sở hữu.
/// </summary>
public sealed class TenantServiceOnboardingCustomDomainClient : IOnboardingCustomDomainClient
{
    private readonly TenantDomainOperationsHandler _domainHandler;

    /// <summary>
    /// Khởi tạo client bằng handler domain registry của Tenant Service.
    /// </summary>
    /// <param name="domainHandler">Handler đăng ký domain persisted trong schema Tenant Service.</param>
    public TenantServiceOnboardingCustomDomainClient(TenantDomainOperationsHandler domainHandler)
    {
        _domainHandler = domainHandler;
    }

    /// <inheritdoc />
    public async Task<OnboardingCustomDomainClientResult> RegisterCustomDomainAsync(
        TenantOnboardingCustomDomainWorkItem item,
        CancellationToken cancellationToken)
    {
        var result = await _domainHandler.RegisterDomainAsync(
            item.TenantId,
            new RegisterDomainRequest(item.CustomDomainName, "CustomDomain", true),
            cancellationToken);

        if (result.IsSuccess)
        {
            return OnboardingCustomDomainClientResult.Success();
        }

        return OnboardingCustomDomainClientResult.Failure(
            NormalizeErrorCode(result.Error.Code),
            NormalizeErrorMessage(result.Error.Message));
    }

    private static string NormalizeErrorCode(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? "custom_domain.register.failed"
            : $"custom_domain.register.{value.Trim()}";
    }

    private static string NormalizeErrorMessage(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? "Custom domain registration failed."
            : value.Trim();
    }
}
