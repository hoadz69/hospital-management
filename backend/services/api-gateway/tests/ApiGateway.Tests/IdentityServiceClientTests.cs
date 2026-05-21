using System.Net;
using ApiGateway.Infrastructure.Identity;
using ClinicSaaS.Contracts.Identity;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Unit test cho HTTP client forward password setup tu Gateway sang Identity Service.
/// </summary>
public sealed class IdentityServiceClientTests
{
    [Fact]
    public async Task CompletePasswordSetupAsync_ForwardsBodyCorrelationHeaderAndPath()
    {
        var tokenId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var request = new CompletePasswordSetupRequest(
            tokenId,
            "raw-token-from-email",
            "StrongPassword!2026");

        using var response = await client.CompletePasswordSetupAsync(
            request,
            "corr-password-setup",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal("/api/identity/password-setup/complete", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal("corr-password-setup", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
        Assert.NotNull(handler.Request.Content);
    }

    [Fact]
    public async Task ClinicAdminLoginAsync_ForwardsBodyCorrelationHeaderAndPath()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var request = new ClinicAdminLoginRequest(
            tenantId,
            "admin@clinic.local",
            "StrongPassword!2026");

        using var response = await client.ClinicAdminLoginAsync(
            request,
            "corr-clinic-admin-login",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal("/api/identity/clinic-admin/login", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal("corr-clinic-admin-login", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
        Assert.NotNull(handler.Request.Content);
    }

    private static IdentityServiceClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://identity-service")
        };

        return new IdentityServiceClient(httpClient);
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
