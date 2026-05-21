using System.Net.Http.Json;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Templates;
using TenantService.Application.Onboarding;

namespace TenantService.Infrastructure.Onboarding;

/// <summary>
/// HTTP client gọi Template Service Owner apply contract cho onboarding worker.
/// </summary>
public sealed class TemplateServiceOnboardingTemplateApplyClient : IOnboardingTemplateApplyClient
{
    private const string OwnerRoleHeaderName = "X-Owner-Role";

    private readonly HttpClient _httpClient;

    /// <summary>
    /// Khởi tạo client với HttpClient đã cấu hình base URL Template Service.
    /// </summary>
    /// <param name="httpClient">HttpClient nội bộ tới Template Service hoặc Gateway nội bộ.</param>
    public TemplateServiceOnboardingTemplateApplyClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public async Task<OnboardingTemplateApplyClientResult> ApplyTemplateAsync(
        TenantOnboardingTemplateApplyWorkItem item,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{item.TenantId}/template/apply")
        {
            Content = JsonContent.Create(new OwnerApplyTemplateRequest(
                item.TemplateId,
                "full",
                item.Reason,
                item.RequestedBy))
        };
        request.Headers.TryAddWithoutValidation(OwnerRoleHeaderName, RoleNames.OwnerSuperAdmin);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return OnboardingTemplateApplyClientResult.Success();
        }

        var statusCode = (int)response.StatusCode;
        return OnboardingTemplateApplyClientResult.Failure(
            $"template.apply.http_{statusCode}",
            $"Template Service owner apply returned {statusCode}.");
    }
}
