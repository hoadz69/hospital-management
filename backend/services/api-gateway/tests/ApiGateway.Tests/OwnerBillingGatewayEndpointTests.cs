using System.Net;
using System.Net.Http.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Billing;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Billing;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Test HTTP boundary cho gateway Owner Admin billing route.
/// </summary>
public sealed class OwnerBillingGatewayEndpointTests
{
    [Fact]
    public async Task TenantBillingRoute_ValidOwnerRole_ForwardsToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-owner-billing");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ForwardedBillingResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.BillingClient.InvocationCount);
        Assert.Equal(RoleNames.OwnerSuperAdmin, fixture.BillingClient.LastOwnerRole);
        Assert.Equal("corr-owner-billing", fixture.BillingClient.LastCorrelationId);
    }

    [Fact]
    public async Task TenantBillingRoute_UsageMetricQuery_ForwardsFilterToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing?usageMetric=active_staff");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("active_staff", fixture.BillingClient.LastUsageMetric);
    }

    [Fact]
    public async Task TenantBillingRoute_UsageLimitStateQuery_ForwardsFilterToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing?usageLimitState=over-limit");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("over-limit", fixture.BillingClient.LastUsageLimitState);
    }

    [Fact]
    public async Task TenantBillingRoute_UsageUnitQuery_ForwardsFilterToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing?usageUnit=gb");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("gb", fixture.BillingClient.LastUsageUnit);
    }

    [Fact]
    public async Task TenantBillingRoute_PlanChangeFromPlanQuery_ForwardsFilterToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing?planChangeFromPlan=starter");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("starter", fixture.BillingClient.LastPlanChangeFromPlan);
    }

    [Fact]
    public async Task TenantBillingRoute_PaymentMethodQuery_ForwardsFilterToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing?paymentMethod=bank_transfer");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("bank_transfer", fixture.BillingClient.LastPaymentMethod);
    }

    [Fact]
    public async Task TenantBillingRoute_PaymentWindowQuery_ForwardsFilterToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing?paymentWindow=last-30-days");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("last-30-days", fixture.BillingClient.LastPaymentWindow);
    }

    [Fact]
    public async Task TenantBillingRoute_PaymentAmountBandQuery_ForwardsFilterToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing?paymentAmountBand=over-5m");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("over-5m", fixture.BillingClient.LastPaymentAmountBand);
    }

    [Fact]
    public async Task TenantBillingRoute_InvoiceDueStateQuery_ForwardsFilterToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing?invoiceDueState=due-soon");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("due-soon", fixture.BillingClient.LastInvoiceDueState);
    }

    [Fact]
    public async Task TenantBillingRoute_InvoiceIssuedWindowQuery_ForwardsFilterToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing?invoiceIssuedWindow=last-30-days");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("last-30-days", fixture.BillingClient.LastInvoiceIssuedWindow);
    }

    [Fact]
    public async Task TenantBillingRoute_PlanChangeReasonQuery_ForwardsFilterToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing?planChangeReason=manual_upgrade");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("manual_upgrade", fixture.BillingClient.LastPlanChangeReason);
    }

    [Fact]
    public async Task TenantBillingRoute_PlanChangeDirectionQuery_ForwardsFilterToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing?planChangeDirection=upgrade");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("upgrade", fixture.BillingClient.LastPlanChangeDirection);
    }

    [Fact]
    public async Task TenantBillingRoute_PlanChangeWindowQuery_ForwardsFilterToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing?planChangeWindow=last-30-days");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("last-30-days", fixture.BillingClient.LastPlanChangeWindow);
    }

    [Fact]
    public async Task TenantBillingInvoiceRoute_ValidOwnerRole_ForwardsToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/invoices/{invoiceId}");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-owner-billing");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingInvoiceDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(invoiceId, body.InvoiceId);
        Assert.Equal(tenantId, fixture.BillingClient.LastInvoiceTenantId);
        Assert.Equal(invoiceId, fixture.BillingClient.LastInvoiceId);
        Assert.Equal(RoleNames.OwnerSuperAdmin, fixture.BillingClient.LastOwnerRole);
        Assert.Equal("corr-owner-billing", fixture.BillingClient.LastCorrelationId);
    }

    [Fact]
    public async Task TenantBillingPlanChangeRoute_ValidOwnerRole_ForwardsToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var planChangeId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/plan-changes/{planChangeId}");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-owner-billing");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingPlanChangeDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(planChangeId, body.PlanChangeId);
        Assert.Equal(tenantId, fixture.BillingClient.LastPlanChangeTenantId);
        Assert.Equal(planChangeId, fixture.BillingClient.LastPlanChangeId);
        Assert.Equal(RoleNames.OwnerSuperAdmin, fixture.BillingClient.LastOwnerRole);
        Assert.Equal("corr-owner-billing", fixture.BillingClient.LastCorrelationId);
    }

    [Fact]
    public async Task TenantBillingUsageRoute_ValidOwnerRole_ForwardsToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var usageId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/usage/{usageId}");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-owner-billing");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingUsageDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(usageId, body.UsageId);
        Assert.Equal(tenantId, fixture.BillingClient.LastUsageTenantId);
        Assert.Equal(usageId, fixture.BillingClient.LastUsageId);
        Assert.Equal(RoleNames.OwnerSuperAdmin, fixture.BillingClient.LastOwnerRole);
        Assert.Equal("corr-owner-billing", fixture.BillingClient.LastCorrelationId);
    }

    [Fact]
    public async Task TenantBillingRoute_MissingOwnerRole_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/owner/tenants/{tenantId}/billing");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.BillingClient.InvocationCount);
    }

    [Fact]
    public async Task TenantBillingRoute_MalformedTenantId_ReturnsBadRequestWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/owner/tenants/not-a-guid/billing");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, fixture.BillingClient.InvocationCount);
    }

    [Fact]
    public async Task BillingReminderRoute_ValidOwnerRole_ForwardsToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{tenantId}/billing/reminder-requests")
        {
            Content = JsonContent.Create(new TenantBillingOperationRequest(
                Guid.NewGuid(),
                null,
                "Nhac tenant thanh toan",
                "owner@clinic.local"))
        };
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-owner-billing");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(1, fixture.BillingClient.OperationInvocationCount);
        Assert.Equal("reminder", fixture.BillingClient.LastOperationType);
        Assert.Equal(RoleNames.OwnerSuperAdmin, fixture.BillingClient.LastOwnerRole);
    }

    [Fact]
    public async Task BillingOperationListRoute_ValidOwnerRole_ForwardsToBillingService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/operation-requests");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-owner-billing");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, fixture.BillingClient.OperationListInvocationCount);
        Assert.Equal(tenantId, fixture.BillingClient.LastOperationListTenantId);
        Assert.Equal(RoleNames.OwnerSuperAdmin, fixture.BillingClient.LastOwnerRole);
    }

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        var billingClient = new RecordingBillingServiceClient();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(billingClient);
        builder.Services.AddSingleton<IBillingServiceClient>(provider =>
            provider.GetRequiredService<RecordingBillingServiceClient>());
        var app = builder.Build();

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.MapOwnerBillingGatewayEndpoints();

        await app.StartAsync();

        return new GatewayFixture(app, app.GetTestClient(), billingClient);
    }

    private sealed class RecordingBillingServiceClient : IBillingServiceClient
    {
        public int InvocationCount { get; private set; }
        public int OperationInvocationCount { get; private set; }
        public int OperationListInvocationCount { get; private set; }
        public int RefundLedgerInvocationCount { get; private set; }
        public int RefundProviderOutboxInvocationCount { get; private set; }
        public string? LastOwnerRole { get; private set; }
        public string? LastCorrelationId { get; private set; }
        public string? LastUsageMetric { get; private set; }
        public string? LastUsageLimitState { get; private set; }
        public string? LastUsageUnit { get; private set; }
        public string? LastPaymentWindow { get; private set; }
        public string? LastPaymentAmountBand { get; private set; }
        public string? LastInvoiceDueState { get; private set; }
        public string? LastInvoiceIssuedWindow { get; private set; }
        public string? LastInvoiceAmountBand { get; private set; }
        public string? LastPlanChangeFromPlan { get; private set; }
        public string? LastPlanChangeReason { get; private set; }
        public string? LastPlanChangeDirection { get; private set; }
        public string? LastPlanChangeWindow { get; private set; }
        public string? LastPaymentMethod { get; private set; }
        public string? LastOperationType { get; private set; }
        public Guid? LastInvoiceTenantId { get; private set; }
        public Guid? LastInvoiceId { get; private set; }
        public Guid? LastPlanChangeTenantId { get; private set; }
        public Guid? LastPlanChangeId { get; private set; }
        public Guid? LastUsageTenantId { get; private set; }
        public Guid? LastUsageId { get; private set; }
        public Guid? LastOperationListTenantId { get; private set; }
        public Guid? LastRefundLedgerTenantId { get; private set; }
        public Guid? LastRefundProviderOutboxTenantId { get; private set; }

        public Task<HttpResponseMessage> GetTenantBillingAsync(
            Guid tenantId,
            string? paymentStatus,
            string? paymentMethod,
            string? paymentWindow,
            string? paymentAmountBand,
            string? invoiceStatus,
            string? invoiceDueState,
            string? invoiceIssuedWindow,
            string? invoiceAmountBand,
            string? planChangeToPlan,
            string? planChangeFromPlan,
            string? planChangeReason,
            string? planChangeDirection,
            string? planChangeWindow,
            string? usageMetric,
            string? usageLimitState,
            string? usageUnit,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;
            LastPaymentMethod = paymentMethod;
            LastPaymentWindow = paymentWindow;
            LastPaymentAmountBand = paymentAmountBand;
            LastInvoiceDueState = invoiceDueState;
            LastInvoiceIssuedWindow = invoiceIssuedWindow;
            LastInvoiceAmountBand = invoiceAmountBand;
            LastPlanChangeFromPlan = planChangeFromPlan;
            LastPlanChangeReason = planChangeReason;
            LastPlanChangeDirection = planChangeDirection;
            LastPlanChangeWindow = planChangeWindow;
            LastUsageMetric = usageMetric;
            LastUsageLimitState = usageLimitState;
            LastUsageUnit = usageUnit;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ForwardedBillingResponse(tenantId))
            });
        }

        public Task<HttpResponseMessage> GetTenantBillingPaymentAsync(
            Guid tenantId,
            Guid paymentId,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingPaymentDetailResponse(
                    paymentId,
                    tenantId,
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
                    1200000m,
                    "bank_transfer",
                    "settled",
                    $"payment:{paymentId:N}",
                    "read-model"))
            });
        }

        public Task<HttpResponseMessage> GetTenantBillingInvoiceAsync(
            Guid tenantId,
            Guid invoiceId,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastInvoiceTenantId = tenantId;
            LastInvoiceId = invoiceId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingInvoiceDetailResponse(
                    invoiceId,
                    tenantId,
                    "INV-OWNER-001",
                    new DateOnly(2026, 5, 1),
                    new DateOnly(2026, 5, 30),
                    1200000m,
                    "open",
                    "read-model"))
            });
        }

        public Task<HttpResponseMessage> GetTenantBillingPlanChangeAsync(
            Guid tenantId,
            Guid planChangeId,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastPlanChangeTenantId = tenantId;
            LastPlanChangeId = planChangeId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingPlanChangeDetailResponse(
                    planChangeId,
                    tenantId,
                    new DateTimeOffset(2026, 5, 1, 10, 0, 0, TimeSpan.Zero),
                    "growth",
                    "enterprise",
                    "manual_upgrade",
                    "read-model"))
            });
        }

        public Task<HttpResponseMessage> GetTenantBillingUsageAsync(
            Guid tenantId,
            Guid usageId,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastUsageTenantId = tenantId;
            LastUsageId = usageId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingUsageDetailResponse(
                    usageId,
                    tenantId,
                    "active_staff",
                    12,
                    30,
                    "users",
                    "read-model"))
            });
        }

        public Task<HttpResponseMessage> CreateBillingOperationAsync(
            Guid tenantId,
            string operationType,
            TenantBillingOperationRequest request,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            OperationInvocationCount++;
            LastOperationType = operationType;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = JsonContent.Create(new TenantBillingOperationResponse(
                    Guid.NewGuid(),
                    tenantId,
                    operationType,
                    "queued",
                    request.InvoiceId,
                    request.TargetPlanCode,
                    request.RequestedBy,
                    request.Reason,
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero)))
            });
        }

        public Task<HttpResponseMessage> ListBillingOperationsAsync(
            Guid tenantId,
            int? limit,
            string? status,
            string? operationType,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            OperationListInvocationCount++;
            LastOperationListTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingOperationListResponse(
                    tenantId,
                    [
                        new TenantBillingOperationResponse(
                            Guid.NewGuid(),
                            tenantId,
                            "reminder",
                            "queued",
                            Guid.NewGuid(),
                            null,
                            "owner@clinic.local",
                            "Review reminder queue",
                            new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero))
                    ]))
            });
        }

        public Task<HttpResponseMessage> GetBillingOperationAsync(
            Guid tenantId,
            Guid operationId,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastOperationListTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingOperationResponse(
                    operationId,
                    tenantId,
                    "reminder",
                    "queued",
                    Guid.NewGuid(),
                    null,
                    "owner@clinic.local",
                    "Review reminder queue",
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero)))
            });
        }

        public Task<HttpResponseMessage> GetBillingOperationMetadataAsync(
            Guid tenantId,
            Guid operationId,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastOperationListTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingOperationMetadataResponse(
                    operationId,
                    tenantId,
                    "{}",
                    "test-stub"))
            });
        }

        public Task<HttpResponseMessage> CancelBillingOperationAsync(
            Guid tenantId,
            Guid operationId,
            TenantBillingOperationCancelRequest request,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastOperationListTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingOperationResponse(
                    operationId,
                    tenantId,
                    "reminder",
                    "cancelled",
                    Guid.NewGuid(),
                    null,
                    request.RequestedBy,
                    request.Reason,
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero)))
            });
        }

        public Task<HttpResponseMessage> RetryBillingOperationAsync(
            Guid tenantId,
            Guid operationId,
            TenantBillingOperationRetryRequest request,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastOperationListTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingOperationResponse(
                    operationId,
                    tenantId,
                    "reminder",
                    "queued",
                    Guid.NewGuid(),
                    null,
                    request.RequestedBy,
                    request.Reason,
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero)))
            });
        }

        public Task<HttpResponseMessage> GetBillingOperationSummaryAsync(
            Guid tenantId,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastOperationListTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingOperationSummaryResponse(
                    tenantId,
                    1,
                    1,
                    0,
                    0,
                    0,
                    0,
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
                    null,
                    null,
                    "read-model"))
            });
        }

        public Task<HttpResponseMessage> ListBillingRefundLedgerAsync(
            Guid tenantId,
            int? limit,
            string? status,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            RefundLedgerInvocationCount++;
            LastRefundLedgerTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingRefundLedgerListResponse(
                    tenantId,
                    [
                        new TenantBillingRefundLedgerResponse(
                            Guid.NewGuid(),
                            tenantId,
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            1200000m,
                            "requested",
                            "owner@clinic.local",
                            "Review refund ledger",
                            null,
                            new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
                            new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero))
                    ]))
            });
        }

        public Task<HttpResponseMessage> GetBillingRefundLedgerSummaryAsync(
            Guid tenantId,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastRefundLedgerTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingRefundLedgerSummaryResponse(
                    tenantId,
                    1,
                    1,
                    0,
                    0,
                    0,
                    0,
                    1200000m,
                    0m,
                    0m,
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
                    null,
                    null,
                    "read-model"))
            });
        }

        public Task<HttpResponseMessage> GetBillingRefundLedgerAsync(
            Guid tenantId,
            Guid refundLedgerId,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastRefundLedgerTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingRefundLedgerResponse(
                    refundLedgerId,
                    tenantId,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    1200000m,
                    "requested",
                    "owner@clinic.local",
                    "Review refund ledger",
                    null,
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero)))
            });
        }

        public Task<HttpResponseMessage> ListBillingRefundProviderOutboxAsync(
            Guid tenantId,
            int? limit,
            string? status,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            RefundProviderOutboxInvocationCount++;
            LastRefundProviderOutboxTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingRefundProviderOutboxListResponse(
                    tenantId,
                    [
                        new TenantBillingRefundProviderOutboxResponse(
                            Guid.NewGuid(),
                            tenantId,
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            "queued-provider-free",
                            null,
                            0,
                            null,
                            null,
                            new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
                            new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero))
                    ]))
            });
        }

        public Task<HttpResponseMessage> GetBillingRefundProviderOutboxSummaryAsync(
            Guid tenantId,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastRefundProviderOutboxTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingRefundProviderOutboxSummaryResponse(
                    tenantId,
                    1,
                    1,
                    0,
                    0,
                    0,
                    0,
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
                    null,
                    "read-model"))
            });
        }

        public Task<HttpResponseMessage> GetBillingRefundProviderOutboxAsync(
            Guid tenantId,
            Guid outboxId,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastRefundProviderOutboxTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new TenantBillingRefundProviderOutboxDetailResponse(
                    outboxId,
                    tenantId,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "queued-provider-free",
                    null,
                    0,
                    null,
                    null,
                    """{"provider":"manual"}""",
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero)))
            });
        }

        public Task<HttpResponseMessage> RetryBillingRefundProviderOutboxAsync(
            Guid tenantId,
            Guid outboxId,
            TenantBillingRefundProviderOutboxRetryRequest request,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastRefundProviderOutboxTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = JsonContent.Create(new TenantBillingRefundProviderOutboxDetailResponse(
                    outboxId,
                    tenantId,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "queued-provider-free",
                    null,
                    1,
                    null,
                    null,
                    """{"provider":"manual"}""",
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
                    new DateTimeOffset(2026, 5, 21, 10, 5, 0, TimeSpan.Zero)))
            });
        }

        public Task<HttpResponseMessage> CancelBillingRefundProviderOutboxAsync(
            Guid tenantId,
            Guid outboxId,
            TenantBillingRefundProviderOutboxCancelRequest request,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastRefundProviderOutboxTenantId = tenantId;
            LastOwnerRole = ownerRole;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = JsonContent.Create(new TenantBillingRefundProviderOutboxDetailResponse(
                    outboxId,
                    tenantId,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "cancelled",
                    null,
                    0,
                    null,
                    null,
                    """{"provider":"manual"}""",
                    new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
                    new DateTimeOffset(2026, 5, 21, 10, 5, 0, TimeSpan.Zero)))
            });
        }

        public Task<HttpResponseMessage> ListClinicInvoicesAsync(Guid tenantId, string? status, string? search, int? limit, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> GetClinicInvoiceAsync(Guid tenantId, Guid invoiceId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> CreateClinicInvoiceAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> ListClinicPaymentsAsync(Guid tenantId, string? status, int? limit, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> CollectClinicPaymentAsync(Guid tenantId, Guid invoiceId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> RequestClinicPaymentRefundAsync(Guid tenantId, Guid paymentId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> CompleteClinicPaymentRefundAsync(Guid tenantId, Guid paymentId, Stream body, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<HttpResponseMessage> GetClinicBillingRevenueAsync(Guid tenantId, string? range, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }

    private sealed record ForwardedBillingResponse(Guid TenantId);

    private sealed record GatewayFixture(
        WebApplication App,
        HttpClient Client,
        RecordingBillingServiceClient BillingClient) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
