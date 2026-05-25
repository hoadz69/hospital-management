using System.Net;
using ApiGateway.Infrastructure.Customer;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Unit test cho HTTP client forward Customer Service tu API Gateway sang CustomerService.
/// </summary>
public sealed class CustomerServiceClientTests
{
    [Fact]
    public async Task ListPatientsAsync_ForwardsTenantHeaderAndPath()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.ListPatientsAsync(tenantId, "corr-patient", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/patients", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-patient", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task CreatePatientAsync_ForwardsPostBody()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        await using var body = new MemoryStream("""{"fullName":"Nguyen Minh Anh"}"""u8.ToArray());

        using var response = await client.CreatePatientAsync(tenantId, body, null, CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/patients", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal("application/json", handler.Request.Content!.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task UpdatePatientAsync_ForwardsPutBody()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        await using var body = new MemoryStream("""{"fullName":"Nguyen Minh Anh"}"""u8.ToArray());

        using var response = await client.UpdatePatientAsync(tenantId, patientId, body, "corr-patient-update", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Put, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/patients/{patientId}", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal("application/json", handler.Request.Content!.Headers.ContentType!.MediaType);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-patient-update", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task UpdatePatientInsuranceAsync_ForwardsPutBody()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        await using var body = new MemoryStream("""{"provider":"BHYT"}"""u8.ToArray());

        using var response = await client.UpdatePatientInsuranceAsync(tenantId, patientId, body, "corr-insurance", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Put, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/patients/{patientId}/insurance", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal("application/json", handler.Request.Content!.Headers.ContentType!.MediaType);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-insurance", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task UpdatePatientEmergencyContactAsync_ForwardsPutBody()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        await using var body = new MemoryStream("""{"name":"Nguyen Minh Anh"}"""u8.ToArray());

        using var response = await client.UpdatePatientEmergencyContactAsync(tenantId, patientId, body, "corr-emergency", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Put, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/patients/{patientId}/emergency-contact", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal("application/json", handler.Request.Content!.Headers.ContentType!.MediaType);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-emergency", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task UpdatePatientMedicalBackgroundAsync_ForwardsPutBody()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        await using var body = new MemoryStream("""{"medicalHistoryChronic":"Tang huyet ap"}"""u8.ToArray());

        using var response = await client.UpdatePatientMedicalBackgroundAsync(tenantId, patientId, body, "corr-medical", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Put, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/patients/{patientId}/medical-background", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal("application/json", handler.Request.Content!.Headers.ContentType!.MediaType);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-medical", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task RegisterPatientPortalActionAsync_ForwardsPostBody()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        await using var body = new MemoryStream("""{"actionType":"mark-read"}"""u8.ToArray());

        using var response = await client.RegisterPatientPortalActionAsync(tenantId, patientId, body, "corr-patient-portal", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/patients/{patientId}/portal-actions", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal("application/json", handler.Request.Content!.Headers.ContentType!.MediaType);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-patient-portal", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task MarkPatientMessageThreadReadAsync_ForwardsPutBody()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var threadId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        await using var body = new MemoryStream("""{"auditReason":"Benh nhan da doc tin nhan"}"""u8.ToArray());

        using var response = await client.MarkPatientMessageThreadReadAsync(tenantId, patientId, threadId, body, "corr-message-read", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Put, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/patients/{patientId}/messages/{threadId}/read", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal("application/json", handler.Request.Content!.Headers.ContentType!.MediaType);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal("corr-message-read", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    private static CustomerServiceClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://customer-service")
        };

        return new CustomerServiceClient(httpClient);
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
