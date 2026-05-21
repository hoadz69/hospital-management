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
