using System.Net;
using ApiGateway.Infrastructure.Http;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Unit test cho <see cref="GatewayForwardingHeadersHandler"/> bảo đảm chuyển tiếp header ngữ cảnh sang downstream.
/// </summary>
public sealed class GatewayForwardingHeadersHandlerTests
{
    [Fact]
    public async Task SendAsync_ForwardsAuthorizationTenantRolesAndCorrelationHeadersFromHttpContext()
    {
        var tenantId = Guid.NewGuid();
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers.Authorization = "Bearer jwt-token-123";
        httpContext.Request.Headers["X-Tenant-Id"] = tenantId.ToString("D");
        httpContext.Request.Headers["X-Clinic-Role"] = "clinic.admin";
        httpContext.Request.Headers["X-Owner-Role"] = "owner.super_admin";
        httpContext.Request.Headers["X-Correlation-Id"] = "corr-handler-1";

        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var captureHandler = new CapturingInnerHandler();
        using var forwardingHandler = new GatewayForwardingHeadersHandler(accessor)
        {
            InnerHandler = captureHandler
        };
        using var invoker = new HttpMessageInvoker(forwardingHandler);
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://downstream/api/test");

        using var response = await invoker.SendAsync(request, CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Bearer jwt-token-123", Assert.Single(captureHandler.LastRequest!.Headers.GetValues("Authorization")));
        Assert.Equal(tenantId.ToString("D"), Assert.Single(captureHandler.LastRequest.Headers.GetValues("X-Tenant-Id")));
        Assert.Equal("clinic.admin", Assert.Single(captureHandler.LastRequest.Headers.GetValues("X-Clinic-Role")));
        Assert.Equal("owner.super_admin", Assert.Single(captureHandler.LastRequest.Headers.GetValues("X-Owner-Role")));
        Assert.Equal("corr-handler-1", Assert.Single(captureHandler.LastRequest.Headers.GetValues("X-Correlation-Id")));
    }

    [Fact]
    public async Task SendAsync_DoesNotDuplicateExplicitlySetHeadersAndReadsCorrelationFromItems()
    {
        var explicitTenantId = Guid.NewGuid();
        var incomingTenantId = Guid.NewGuid();
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers.Authorization = "Bearer jwt-token-xyz";
        httpContext.Request.Headers["X-Tenant-Id"] = incomingTenantId.ToString("D");
        httpContext.Request.Headers["X-Clinic-Role"] = "clinic.admin";
        httpContext.Items["X-Correlation-Id"] = "corr-from-items";

        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var captureHandler = new CapturingInnerHandler();
        using var forwardingHandler = new GatewayForwardingHeadersHandler(accessor)
        {
            InnerHandler = captureHandler
        };
        using var invoker = new HttpMessageInvoker(forwardingHandler);
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://downstream/api/test");
        request.Headers.TryAddWithoutValidation("X-Tenant-Id", explicitTenantId.ToString("D"));

        using var response = await invoker.SendAsync(request, CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(explicitTenantId.ToString("D"), Assert.Single(captureHandler.LastRequest!.Headers.GetValues("X-Tenant-Id")));
        Assert.Equal("Bearer jwt-token-xyz", Assert.Single(captureHandler.LastRequest.Headers.GetValues("Authorization")));
        Assert.Equal("clinic.admin", Assert.Single(captureHandler.LastRequest.Headers.GetValues("X-Clinic-Role")));
        Assert.Equal("corr-from-items", Assert.Single(captureHandler.LastRequest.Headers.GetValues("X-Correlation-Id")));
    }

    [Fact]
    public async Task SendAsync_WithoutHttpContext_SendsRequestCleanly()
    {
        var accessor = new HttpContextAccessor { HttpContext = null };
        var captureHandler = new CapturingInnerHandler();
        using var forwardingHandler = new GatewayForwardingHeadersHandler(accessor)
        {
            InnerHandler = captureHandler
        };
        using var invoker = new HttpMessageInvoker(forwardingHandler);
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://downstream/api/health");

        using var response = await invoker.SendAsync(request, CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(captureHandler.LastRequest!.Headers.Contains("Authorization"));
        Assert.False(captureHandler.LastRequest.Headers.Contains("X-Tenant-Id"));
    }

    private sealed class CapturingInnerHandler : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
