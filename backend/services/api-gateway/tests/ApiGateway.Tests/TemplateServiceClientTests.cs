using System.Net;
using System.Net.Http.Json;
using ApiGateway.Infrastructure.Templates;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Templates;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Unit test cho HTTP client forward Owner template apply tu API Gateway sang Template Service.
/// </summary>
public sealed class TemplateServiceClientTests
{
    [Fact]
    public async Task ApplyTemplateAsOwnerAsync_ForwardsOwnerHeadersBodyAndPath()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var request = new OwnerApplyTemplateRequest(
            "dental",
            "full",
            "Khoi tao onboarding",
            "owner@clinic.local");

        using var response = await client.ApplyTemplateAsOwnerAsync(
            tenantId,
            request,
            RoleNames.OwnerSuperAdmin,
            "corr-template",
            CancellationToken.None);
        var forwarded = await handler.Request!.Content!.ReadFromJsonAsync<OwnerApplyTemplateRequest>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Post, handler.Request.Method);
        Assert.Equal($"/api/owner/tenants/{tenantId}/template/apply", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(RoleNames.OwnerSuperAdmin, handler.Request.Headers.GetValues("X-Owner-Role").Single());
        Assert.Equal("corr-template", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
        Assert.Equal("dental", forwarded!.TemplateKey);
        Assert.Equal("Khoi tao onboarding", forwarded.Reason);
    }

    [Fact]
    public async Task ListTemplatesAsync_ForwardsCorrelationAndPath()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.ListTemplatesAsync("corr-template-list", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal("/api/templates/", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal("corr-template-list", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task GetTemplateAsync_ForwardsEscapedTemplateKeyAndCorrelation()
    {
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTemplateAsync("dental premium", "corr-template-detail", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal("/api/templates/dental%20premium", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal("corr-template-detail", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task ApplyTemplateAsync_ForwardsTenantHeadersBodyAndPath()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var request = new ApplyTemplateRequest("general", "style-only", "clinic-admin");

        using var response = await client.ApplyTemplateAsync(
            tenantId,
            request,
            "corr-template-apply",
            CancellationToken.None);
        var forwarded = await handler.Request!.Content!.ReadFromJsonAsync<ApplyTemplateRequest>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Post, handler.Request.Method);
        Assert.Equal($"/api/tenants/{tenantId}/template/apply", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-template-apply", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
        Assert.Equal("general", forwarded!.TemplateKey);
        Assert.Equal("style-only", forwarded.Mode);
    }

    [Fact]
    public async Task GetActiveTemplateAsync_ForwardsTenantHeadersAndPath()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetActiveTemplateAsync(tenantId, "corr-template-active", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/template/active", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-template-active", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task PreviewDiffAsync_ForwardsTenantHeadersBodyAndPath()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var request = new ApplyTemplateRequest("pediatric", "content-only", "clinic-admin");

        using var response = await client.PreviewDiffAsync(
            tenantId,
            request,
            "corr-template-diff",
            CancellationToken.None);
        var forwarded = await handler.Request!.Content!.ReadFromJsonAsync<ApplyTemplateRequest>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Post, handler.Request.Method);
        Assert.Equal($"/api/tenants/{tenantId}/template/preview-diff", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-template-diff", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
        Assert.Equal("pediatric", forwarded!.TemplateKey);
        Assert.Equal("content-only", forwarded.Mode);
    }

    private static TemplateServiceClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://template-service")
        };

        return new TemplateServiceClient(httpClient);
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { ok = true })
            });
        }
    }
}
