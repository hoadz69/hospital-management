using System.Net;
using System.Net.Http.Json;
using ApiGateway.Infrastructure.Catalog;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Unit test cho HTTP client forward Catalog Service tu API Gateway sang CatalogService.
/// </summary>
public sealed class CatalogServiceClientTests
{
    [Fact]
    public async Task UpdateServiceAsync_ForwardsPutPathHeadersAndBody()
    {
        var tenantId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        await using var body = new MemoryStream(
            """{"name":"Kham moi","durationMinutes":45,"status":"inactive"}"""u8.ToArray());

        using var response = await client.UpdateServiceAsync(tenantId, serviceId, body, "corr-service", CancellationToken.None);
        var forwarded = await handler.Request!.Content!.ReadFromJsonAsync<Dictionary<string, object>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Put, handler.Request.Method);
        Assert.Equal($"/api/tenants/{tenantId}/catalog/services/{serviceId}", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-service", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
        Assert.Equal("application/json", handler.Request.Content!.Headers.ContentType!.MediaType);
        Assert.Equal("Kham moi", forwarded!["name"].ToString());
        Assert.Equal("inactive", forwarded["status"].ToString());
    }

    [Fact]
    public async Task UpdateStaffScheduleAsync_ForwardsPutPathHeadersAndBody()
    {
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        await using var body = new MemoryStream(
            """{"schedule":[{"dayOfWeek":1,"startTime":"08:00","endTime":"12:00","isAvailable":true}],"assignedServices":[]}"""u8.ToArray());

        using var response = await client.UpdateStaffScheduleAsync(tenantId, staffId, body, "corr-staff-schedule", CancellationToken.None);
        var forwarded = await handler.Request!.Content!.ReadFromJsonAsync<Dictionary<string, object>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Put, handler.Request.Method);
        Assert.Equal($"/api/tenants/{tenantId}/catalog/staff/{staffId}/schedule", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-staff-schedule", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
        Assert.Equal("application/json", handler.Request.Content!.Headers.ContentType!.MediaType);
        Assert.True(forwarded!.ContainsKey("schedule"));
        Assert.True(forwarded.ContainsKey("assignedServices"));
    }

    private static CatalogServiceClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://catalog-service")
        };

        return new CatalogServiceClient(httpClient);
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
