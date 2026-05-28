using System.Net;
using ApiGateway.Infrastructure.Billing;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Billing;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Unit test cho HTTP client forward Billing Service tu API Gateway sang BillingService.
/// </summary>
public sealed class BillingServiceClientTests
{
    [Fact]
    public async Task GetTenantBillingAsync_ForwardsOwnerHeaderAndPath()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingAsync(
            tenantId,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(RoleNames.OwnerSuperAdmin, handler.Request.Headers.GetValues("X-Owner-Role").Single());
        Assert.Equal("corr-billing", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task GetTenantBillingAsync_ForwardsUsageMetricQuery()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingAsync(
            tenantId,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            "active_staff",
            null,
            null,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing?usageMetric=active_staff", handler.Request!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetTenantBillingAsync_ForwardsUsageLimitStateQuery()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingAsync(
            tenantId,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            "over-limit",
            null,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing?usageLimitState=over-limit", handler.Request!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetTenantBillingAsync_ForwardsUsageUnitQuery()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingAsync(
            tenantId,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            "gb",
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing?usageUnit=gb", handler.Request!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetTenantBillingAsync_ForwardsPlanChangeFromPlanQuery()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingAsync(
            tenantId,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            "starter",
            null,
            null,
            null,
            null,
            null,
            null,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing?planChangeFromPlan=starter", handler.Request!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetTenantBillingAsync_ForwardsPaymentMethodQuery()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingAsync(
            tenantId,
            null,
            "bank_transfer",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing?paymentMethod=bank_transfer", handler.Request!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetTenantBillingAsync_ForwardsInvoiceDueStateQuery()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingAsync(
            tenantId,
            null,
            null,
            null,
            null,
            null,
            "due-soon",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing?invoiceDueState=due-soon", handler.Request!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetTenantBillingAsync_ForwardsInvoiceIssuedWindowQuery()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingAsync(
            tenantId,
            null,
            null,
            null,
            null,
            null,
            null,
            "last-30-days",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing?invoiceIssuedWindow=last-30-days", handler.Request!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetTenantBillingAsync_ForwardsPaymentWindowQuery()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingAsync(
            tenantId,
            null,
            null,
            "last-30-days",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing?paymentWindow=last-30-days", handler.Request!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetTenantBillingAsync_ForwardsPaymentAmountBandQuery()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingAsync(
            tenantId,
            null,
            null,
            null,
            "over-5m",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing?paymentAmountBand=over-5m", handler.Request!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetTenantBillingAsync_ForwardsPlanChangeReasonQuery()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingAsync(
            tenantId,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            "manual_upgrade",
            null,
            null,
            null,
            null,
            null,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing?planChangeReason=manual_upgrade", handler.Request!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetTenantBillingAsync_ForwardsPlanChangeDirectionQuery()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingAsync(
            tenantId,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            "upgrade",
            null,
            null,
            null,
            null,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing?planChangeDirection=upgrade", handler.Request!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetTenantBillingAsync_ForwardsPlanChangeWindowQuery()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingAsync(
            tenantId,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            "last-30-days",
            null,
            null,
            null,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing?planChangeWindow=last-30-days", handler.Request!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetTenantBillingInvoiceAsync_ForwardsOwnerHeaderAndPath()
    {
        var tenantId = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingInvoiceAsync(
            tenantId,
            invoiceId,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing/invoices/{invoiceId}", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(RoleNames.OwnerSuperAdmin, handler.Request.Headers.GetValues("X-Owner-Role").Single());
        Assert.Equal("corr-billing", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task GetTenantBillingPlanChangeAsync_ForwardsOwnerHeaderAndPath()
    {
        var tenantId = Guid.NewGuid();
        var planChangeId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingPlanChangeAsync(
            tenantId,
            planChangeId,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing/plan-changes/{planChangeId}", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(RoleNames.OwnerSuperAdmin, handler.Request.Headers.GetValues("X-Owner-Role").Single());
        Assert.Equal("corr-billing", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task GetTenantBillingUsageAsync_ForwardsOwnerHeaderAndPath()
    {
        var tenantId = Guid.NewGuid();
        var usageId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);

        using var response = await client.GetTenantBillingUsageAsync(
            tenantId,
            usageId,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing/usage/{usageId}", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(RoleNames.OwnerSuperAdmin, handler.Request.Headers.GetValues("X-Owner-Role").Single());
        Assert.Equal("corr-billing", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task CreateBillingOperationAsync_ForwardsBodyOwnerHeaderAndPath()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var request = new TenantBillingOperationRequest(
            Guid.Parse("aaaaaaaa-1111-4222-8333-bbbbbbbbbbbb"),
            null,
            "Nhac tenant thanh toan",
            "owner@clinic.local");

        using var response = await client.CreateBillingOperationAsync(
            tenantId,
            "reminder",
            request,
            RoleNames.OwnerSuperAdmin,
            "corr-billing",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal($"/api/owner/tenants/{tenantId}/billing/reminder-requests", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(RoleNames.OwnerSuperAdmin, handler.Request.Headers.GetValues("X-Owner-Role").Single());
        Assert.Equal("corr-billing", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
        Assert.NotNull(handler.Request.Content);
    }

    private static BillingServiceClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://billing-service")
        };

        return new BillingServiceClient(httpClient);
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
