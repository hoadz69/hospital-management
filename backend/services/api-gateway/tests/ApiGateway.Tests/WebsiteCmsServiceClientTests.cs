using System.Net;
using System.Net.Http.Json;
using ApiGateway.Infrastructure.WebsiteCms;
using ClinicSaaS.Contracts.WebsiteCms;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Unit test cho HTTP client forward Website CMS tu API Gateway sang WebsiteCmsService.
/// </summary>
public sealed class WebsiteCmsServiceClientTests
{
    [Fact]
    public async Task GetWebsiteSettingsAsync_ForwardsTenantHeaderAndPath()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetWebsiteSettingsAsync(tenantId, "corr-1", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/website/settings", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-1", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task UpsertWebsiteSettingsAsync_ForwardsPutBody()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var request = new UpsertWebsiteSettingsRequest(
            "dental",
            null,
            null,
            new Dictionary<string, string> { ["primary"] = "#125E6A" },
            new WebsiteContactInfo(null, null, null, null),
            new Dictionary<string, string>(),
            new WebsiteSeoMeta("Title", "Description", ["clinic"]),
            null);

        using var response = await client.UpsertWebsiteSettingsAsync(tenantId, request, null, CancellationToken.None);
        var forwarded = await handler.Request!.Content!.ReadFromJsonAsync<UpsertWebsiteSettingsRequest>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Put, handler.Request.Method);
        Assert.Equal("dental", forwarded!.ThemeKey);
    }

    [Fact]
    public async Task UploadLogoAsync_ForwardsMultipartBodyToTenantLogoEndpoint()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        using var content = BuildLogoContent();

        using var response = await client.UploadLogoAsync(tenantId, content, "corr-logo", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/website/assets/logos", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-logo", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
        Assert.StartsWith("multipart/form-data", handler.Request.Content!.Headers.ContentType!.MediaType, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PublishWebsiteAsync_ForwardsPostToTenantPublishEndpoint()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.PublishWebsiteAsync(tenantId, null, CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/website/publish", handler.Request.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task SliderMethods_ForwardExpectedTenantRoutesAndBodies()
    {
        var tenantId = Guid.NewGuid();
        var slideId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var request = new UpsertSliderRequest("Hero", "Subtitle", "/hero.webp", "Book", "/booking", 2, true);

        using var listResponse = await client.ListSlidersAsync(tenantId, null, CancellationToken.None);
        using var createResponse = await client.CreateSliderAsync(tenantId, request, "corr-slider", CancellationToken.None);
        using var updateResponse = await client.UpdateSliderAsync(tenantId, slideId, request, null, CancellationToken.None);
        using var deleteResponse = await client.DeleteSliderAsync(tenantId, slideId, null, CancellationToken.None);

        Assert.All([listResponse, createResponse, updateResponse, deleteResponse], response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        AssertForwarded(handler.Requests[0], HttpMethod.Get, $"/api/tenants/{tenantId}/website/sliders", tenantId);
        AssertForwarded(handler.Requests[1], HttpMethod.Post, $"/api/tenants/{tenantId}/website/sliders", tenantId, "corr-slider");
        AssertForwarded(handler.Requests[2], HttpMethod.Put, $"/api/tenants/{tenantId}/website/sliders/{slideId}", tenantId);
        AssertForwarded(handler.Requests[3], HttpMethod.Delete, $"/api/tenants/{tenantId}/website/sliders/{slideId}", tenantId);

        var created = await handler.Requests[1].Content!.ReadFromJsonAsync<UpsertSliderRequest>();
        var updated = await handler.Requests[2].Content!.ReadFromJsonAsync<UpsertSliderRequest>();
        Assert.Equal("Hero", created!.Title);
        Assert.Equal(2, updated!.Order);
    }

    [Fact]
    public async Task PageMethods_ForwardExpectedTenantRoutesAndBodies()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var request = new UpsertWebsitePageRequest(
            [new WebsitePageSection("hero", "HeroPrimary", new Dictionary<string, string> { ["title"] = "Clinic" })],
            "draft");

        using var listResponse = await client.ListPagesAsync(tenantId, null, CancellationToken.None);
        using var getResponse = await client.GetPageAsync(tenantId, "home page", "corr-page", CancellationToken.None);
        using var upsertResponse = await client.UpsertPageAsync(tenantId, "home page", request, null, CancellationToken.None);

        Assert.All([listResponse, getResponse, upsertResponse], response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        AssertForwarded(handler.Requests[0], HttpMethod.Get, $"/api/tenants/{tenantId}/website/pages", tenantId);
        AssertForwarded(handler.Requests[1], HttpMethod.Get, $"/api/tenants/{tenantId}/website/pages/home%20page", tenantId, "corr-page");
        AssertForwarded(handler.Requests[2], HttpMethod.Put, $"/api/tenants/{tenantId}/website/pages/home%20page", tenantId);

        var forwarded = await handler.Requests[2].Content!.ReadFromJsonAsync<UpsertWebsitePageRequest>();
        Assert.Equal("draft", forwarded!.PublishStatus);
        Assert.Single(forwarded.Sections);
    }

    [Fact]
    public async Task GetPublishHistoryAsync_ForwardsTenantHistoryEndpoint()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetPublishHistoryAsync(tenantId, "corr-history", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertForwarded(handler.Request!, HttpMethod.Get, $"/api/tenants/{tenantId}/website/publish-history", tenantId, "corr-history");
    }

    [Fact]
    public async Task RecordPublishHistoryExportAsync_ForwardsTenantExportEndpointAndBody()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var request = new WebsitePublishHistoryExportRequest("clinic-admin-ui", "publish-history.export.from.test", "csv");

        using var response = await client.RecordPublishHistoryExportAsync(tenantId, request, "corr-export", CancellationToken.None);
        var forwarded = await handler.Request!.Content!.ReadFromJsonAsync<WebsitePublishHistoryExportRequest>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertForwarded(handler.Request, HttpMethod.Post, $"/api/tenants/{tenantId}/website/publish-history/export-requests", tenantId, "corr-export");
        Assert.Equal("csv", forwarded!.Format);
    }

    [Fact]
    public async Task GetPublishDiffAsync_ForwardsEscapedTenantDiffEndpoint()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetPublishDiffAsync(tenantId, "site 1", "corr-diff", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertForwarded(handler.Request!, HttpMethod.Get, $"/api/tenants/{tenantId}/website/publish-history/site%201/diff", tenantId, "corr-diff");
    }

    [Fact]
    public async Task RequestPublishRollbackAsync_ForwardsEscapedTenantRollbackEndpointAndBody()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var request = new WebsitePublishRollbackRequest("clinic-admin-ui", "rollback.requested.from.test");

        using var response = await client.RequestPublishRollbackAsync(tenantId, "site 1", request, "corr-rollback", CancellationToken.None);
        var forwarded = await handler.Request!.Content!.ReadFromJsonAsync<WebsitePublishRollbackRequest>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertForwarded(handler.Request, HttpMethod.Post, $"/api/tenants/{tenantId}/website/publish-history/site%201/rollback-requests", tenantId, "corr-rollback");
        Assert.Equal("rollback.requested.from.test", forwarded!.AuditReason);
    }

    [Fact]
    public async Task RestorePublishSnapshotAsync_ForwardsEscapedTenantRestoreEndpointAndBody()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var request = new WebsitePublishRestoreRequest("clinic-admin-ui", "restore.requested.from.test");

        using var response = await client.RestorePublishSnapshotAsync(tenantId, "site 1", request, "corr-restore", CancellationToken.None);
        var forwarded = await handler.Request!.Content!.ReadFromJsonAsync<WebsitePublishRestoreRequest>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertForwarded(handler.Request, HttpMethod.Post, $"/api/tenants/{tenantId}/website/publish-history/site%201/restore", tenantId, "corr-restore");
        Assert.Equal("restore.requested.from.test", forwarded!.AuditReason);
    }

    private static void AssertForwarded(
        HttpRequestMessage request,
        HttpMethod method,
        string pathAndQuery,
        Guid tenantId,
        string? correlationId = null)
    {
        Assert.Equal(method, request.Method);
        Assert.Equal(pathAndQuery, request.RequestUri!.PathAndQuery);
        Assert.Equal(tenantId.ToString(), request.Headers.GetValues("X-Tenant-Id").Single());

        if (correlationId is not null)
        {
            Assert.Equal(correlationId, request.Headers.GetValues("X-Correlation-Id").Single());
        }
    }

    private static WebsiteCmsServiceClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://website-cms-service")
        };

        return new WebsiteCmsServiceClient(httpClient);
    }

    private static MultipartFormDataContent BuildLogoContent()
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent([1, 2, 3]);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        content.Add(file, "file", "logo.png");
        return content;
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Requests.Add(request);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { ok = true })
            });
        }
    }
}
