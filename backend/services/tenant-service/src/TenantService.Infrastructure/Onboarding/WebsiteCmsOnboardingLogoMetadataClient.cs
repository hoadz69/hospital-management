using System.Net.Http.Json;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.WebsiteCms;
using Microsoft.Extensions.Options;
using TenantService.Application.Onboarding;

namespace TenantService.Infrastructure.Onboarding;

/// <summary>
/// HTTP client đồng bộ logo metadata onboarding sang Website CMS settings.
/// </summary>
public sealed class WebsiteCmsOnboardingLogoMetadataClient : IOnboardingLogoMetadataClient
{
    private const string TenantHeaderName = "X-Tenant-Id";
    private const string ClinicRoleHeaderName = "X-Clinic-Role";

    private readonly HttpClient _httpClient;
    private readonly OnboardingLogoMetadataWorkerOptions _options;

    /// <summary>
    /// Khởi tạo client bằng HttpClient đã cấu hình Website CMS base URL và options logo metadata.
    /// </summary>
    /// <param name="httpClient">HttpClient nội bộ tới Website CMS Service.</param>
    /// <param name="options">Options dùng để tạo logo URL public.</param>
    public WebsiteCmsOnboardingLogoMetadataClient(
        HttpClient httpClient,
        IOptions<OnboardingLogoMetadataWorkerOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    /// <inheritdoc />
    public async Task<OnboardingLogoMetadataClientResult> SyncLogoMetadataAsync(
        TenantOnboardingLogoMetadataWorkItem item,
        CancellationToken cancellationToken)
    {
        var settingsPath = $"/api/tenants/{item.TenantId}/website/settings";
        using var getRequest = CreateRequest(HttpMethod.Get, settingsPath, item.TenantId);
        using var getResponse = await _httpClient.SendAsync(getRequest, cancellationToken);
        if (!getResponse.IsSuccessStatusCode)
        {
            return ToFailure("get", getResponse);
        }

        var settings = await getResponse.Content.ReadFromJsonAsync<WebsiteSettingsResponse>(cancellationToken);
        if (settings is null)
        {
            return OnboardingLogoMetadataClientResult.Failure(
                "logo.metadata.website_cms.empty_response",
                "Website CMS settings response was empty.");
        }

        var request = new UpsertWebsiteSettingsRequest(
            settings.ThemeKey,
            _options.BuildLogoUrl(item.TenantId, item.LogoFileName),
            settings.FaviconUrl,
            settings.BrandColors,
            settings.ContactInfo,
            settings.SocialLinks,
            settings.SeoMeta,
            settings.CustomDomain,
            settings.HomepageModules,
            settings.NavigationItems);

        using var putRequest = CreateRequest(HttpMethod.Put, settingsPath, item.TenantId);
        putRequest.Content = JsonContent.Create(request);
        using var putResponse = await _httpClient.SendAsync(putRequest, cancellationToken);
        return putResponse.IsSuccessStatusCode
            ? OnboardingLogoMetadataClientResult.Success()
            : ToFailure("put", putResponse);
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string path, Guid tenantId)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.TryAddWithoutValidation(TenantHeaderName, tenantId.ToString("D"));
        request.Headers.TryAddWithoutValidation(ClinicRoleHeaderName, RoleNames.ClinicAdmin);
        return request;
    }

    private static OnboardingLogoMetadataClientResult ToFailure(string step, HttpResponseMessage response)
    {
        var statusCode = (int)response.StatusCode;
        return OnboardingLogoMetadataClientResult.Failure(
            $"logo.metadata.website_cms.{step}.http_{statusCode}",
            $"Website CMS logo metadata {step} returned {statusCode}.");
    }
}
