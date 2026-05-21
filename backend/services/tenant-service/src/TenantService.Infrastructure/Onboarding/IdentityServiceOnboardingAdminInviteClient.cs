using System.Net.Http.Json;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Identity;
using TenantService.Application.Onboarding;

namespace TenantService.Infrastructure.Onboarding;

/// <summary>
/// HTTP client gọi Identity Service Owner Clinic Admin invite contract cho onboarding worker.
/// </summary>
public sealed class IdentityServiceOnboardingAdminInviteClient : IOnboardingAdminInviteClient
{
    private const string OwnerRoleHeaderName = "X-Owner-Role";

    private readonly HttpClient _httpClient;

    /// <summary>
    /// Khởi tạo client với HttpClient đã cấu hình base URL Identity Service.
    /// </summary>
    /// <param name="httpClient">HttpClient nội bộ tới Identity Service hoặc Gateway nội bộ.</param>
    public IdentityServiceOnboardingAdminInviteClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public async Task<OnboardingAdminInviteClientResult> CreateInviteAsync(
        TenantOnboardingAdminInviteWorkItem item,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{item.TenantId}/identity/clinic-admin-invites")
        {
            Content = JsonContent.Create(new OwnerClinicAdminInviteRequest(
                item.InviteEmail,
                item.RequestedBy,
                item.Reason))
        };
        request.Headers.TryAddWithoutValidation(OwnerRoleHeaderName, RoleNames.OwnerSuperAdmin);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return OnboardingAdminInviteClientResult.Success();
        }

        var statusCode = (int)response.StatusCode;
        return OnboardingAdminInviteClientResult.Failure(
            $"admin_invite.identity.http_{statusCode}",
            $"Identity clinic admin invite returned {statusCode}.");
    }
}
