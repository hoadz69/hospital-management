using System.Net;
using System.Net.Http.Json;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.WebsiteCms;
using Microsoft.Extensions.Options;
using TenantService.Application.Onboarding;
using TenantService.Infrastructure.Onboarding;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho HTTP client đồng bộ logo metadata từ Tenant Service sang Website CMS.
/// </summary>
public sealed class WebsiteCmsOnboardingLogoMetadataClientTests
{
    [Fact]
    public async Task SyncLogoMetadataAsync_SettingsGetAndPutSucceeded_SendsTenantScopedClinicAdminRequests()
    {
        var tenantId = Guid.Parse("aaaaaaaa-1111-4222-8333-bbbbbbbbbbbb");
        var handler = new RecordingWebsiteCmsHandler(CreateSettingsResponse(tenantId), HttpStatusCode.OK);
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://website-cms.local")
        };
        var options = Options.Create(new OnboardingLogoMetadataWorkerOptions
        {
            LogoUrlPrefix = "/assets/tenants"
        });
        var client = new WebsiteCmsOnboardingLogoMetadataClient(httpClient, options);
        var item = new TenantOnboardingLogoMetadataWorkItem(
            Guid.NewGuid(),
            tenantId,
            "logo.png",
            "owner@clinic.local",
            "Gan logo khi onboarding");

        var result = await client.SyncLogoMetadataAsync(item, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, handler.Requests.Count);
        Assert.All(handler.Requests, request =>
        {
            Assert.Equal($"/api/tenants/{tenantId:D}/website/settings", request.RequestUri!.AbsolutePath);
            Assert.Equal(tenantId.ToString("D"), Assert.Single(request.Headers.GetValues("X-Tenant-Id")));
            Assert.Equal(RoleNames.ClinicAdmin, Assert.Single(request.Headers.GetValues("X-Clinic-Role")));
        });
        Assert.Equal(HttpMethod.Get, handler.Requests[0].Method);
        Assert.Equal(HttpMethod.Put, handler.Requests[1].Method);
        Assert.NotNull(handler.LastUpsertRequest);
        Assert.Equal($"/assets/tenants/{tenantId:D}/logos/logo.png", handler.LastUpsertRequest!.LogoUrl);
        Assert.Equal("dental", handler.LastUpsertRequest.ThemeKey);
        Assert.Equal("https://clinic.local", handler.LastUpsertRequest.CustomDomain);
    }

    [Fact]
    public async Task SyncLogoMetadataAsync_GetFailed_ReturnsSafeFailure()
    {
        var tenantId = Guid.NewGuid();
        var handler = new RecordingWebsiteCmsHandler(null, HttpStatusCode.NotFound);
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://website-cms.local")
        };
        var client = new WebsiteCmsOnboardingLogoMetadataClient(
            httpClient,
            Options.Create(new OnboardingLogoMetadataWorkerOptions()));
        var item = new TenantOnboardingLogoMetadataWorkItem(
            Guid.NewGuid(),
            tenantId,
            "logo.png",
            "owner@clinic.local",
            "Gan logo khi onboarding");

        var result = await client.SyncLogoMetadataAsync(item, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("logo.metadata.website_cms.get.http_404", result.ErrorCode);
        Assert.Equal("Website CMS logo metadata get returned 404.", result.ErrorMessage);
        Assert.Single(handler.Requests);
    }

    private static WebsiteSettingsResponse CreateSettingsResponse(Guid tenantId)
    {
        return new WebsiteSettingsResponse(
            tenantId,
            "dental",
            "/old-logo.png",
            "/favicon.ico",
            new Dictionary<string, string> { ["primary"] = "#006b6f" },
            new WebsiteContactInfo("0900000000", "clinic@example.local", "Quan 1", null),
            new Dictionary<string, string> { ["facebook"] = "https://facebook.example.local" },
            new WebsiteSeoMeta("Clinic", "Clinic SEO", ["clinic"]),
            "https://clinic.local",
            new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero));
    }

    private sealed class RecordingWebsiteCmsHandler : HttpMessageHandler
    {
        private readonly WebsiteSettingsResponse? _settingsResponse;
        private readonly HttpStatusCode _getStatusCode;

        public RecordingWebsiteCmsHandler(WebsiteSettingsResponse? settingsResponse, HttpStatusCode getStatusCode)
        {
            _settingsResponse = settingsResponse;
            _getStatusCode = getStatusCode;
        }

        public List<HttpRequestMessage> Requests { get; } = [];

        public UpsertWebsiteSettingsRequest? LastUpsertRequest { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests.Add(CloneRequestWithoutContent(request));
            if (request.Method == HttpMethod.Get)
            {
                return _settingsResponse is null
                    ? new HttpResponseMessage(_getStatusCode)
                    : new HttpResponseMessage(_getStatusCode)
                    {
                        Content = JsonContent.Create(_settingsResponse)
                    };
            }

            if (request.Method == HttpMethod.Put)
            {
                LastUpsertRequest = await request.Content!.ReadFromJsonAsync<UpsertWebsiteSettingsRequest>(
                    cancellationToken);
                return new HttpResponseMessage(HttpStatusCode.OK);
            }

            return new HttpResponseMessage(HttpStatusCode.MethodNotAllowed);
        }

        private static HttpRequestMessage CloneRequestWithoutContent(HttpRequestMessage request)
        {
            var clone = new HttpRequestMessage(request.Method, request.RequestUri);
            foreach (var header in request.Headers)
            {
                clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            return clone;
        }
    }
}
