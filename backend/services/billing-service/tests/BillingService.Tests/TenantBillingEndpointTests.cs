using System.Net;
using System.Net.Http.Json;
using BillingService.Api.Endpoints;
using BillingService.Application.Billing;
using BillingService.Application;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Billing;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BillingService.Tests;

/// <summary>
/// HTTP boundary tests cho Billing Service Owner Admin read-only contract.
/// </summary>
public sealed class TenantBillingEndpointTests
{
    /// <summary>
    /// Xác nhận request Owner hợp lệ đọc được billing snapshot và không cần tenant context.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_ValidOwnerRole_ReturnsBillingSnapshot()
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateFixtureAsync(CreateBillingDetail(tenantId));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-billing");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal("read-model", body.Source);
    }

    /// <summary>
    /// Xác nhận query `usageMetric` lọc usage snapshot trong tenant billing response.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_UsageMetricFilter_ReturnsFilteredUsage()
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateFixtureAsync(CreateBillingDetail(tenantId));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing?usageMetric=active_staff");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        var usage = Assert.Single(body.Usage);
        Assert.Equal("active_staff", usage.Metric);
        Assert.NotEmpty(body.Invoices);
        Assert.NotEmpty(body.Payments);
        Assert.NotEmpty(body.PlanChanges);
    }

    /// <summary>
    /// Xác nhận query `usageLimitState` lọc usage vượt giới hạn trong tenant billing response.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_UsageLimitStateFilter_ReturnsFilteredUsage()
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateFixtureAsync(CreateBillingDetail(tenantId));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing?usageLimitState=over-limit");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        var usage = Assert.Single(body.Usage);
        Assert.Equal("storage_gb", usage.Metric);
    }

    /// <summary>
    /// Xác nhận query `usageUnit` lọc usage snapshot theo đơn vị trong tenant billing response.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_UsageUnitFilter_ReturnsFilteredUsage()
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateFixtureAsync(CreateBillingDetail(tenantId));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing?usageUnit=gb");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        var usage = Assert.Single(body.Usage);
        Assert.Equal("storage_gb", usage.Metric);
        Assert.Equal("GB", usage.Unit);
    }

    /// <summary>
    /// Xác nhận query `planChangeFromPlan` lọc lịch sử đổi gói theo gói nguồn trong tenant billing response.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_PlanChangeFromPlanFilter_ReturnsFilteredPlanChanges()
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateFixtureAsync(CreateBillingDetail(tenantId));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing?planChangeFromPlan=starter");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        var planChange = Assert.Single(body.PlanChanges);
        Assert.Equal("starter", planChange.FromPlanCode);
        Assert.NotEmpty(body.Invoices);
        Assert.NotEmpty(body.Payments);
        Assert.NotEmpty(body.Usage);
    }

    /// <summary>
    /// Xác nhận query `paymentMethod` lọc payment history theo phương thức thanh toán.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_PaymentMethodFilter_ReturnsFilteredPayments()
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateFixtureAsync(CreateBillingDetail(tenantId));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing?paymentMethod=bank_transfer");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        var payment = Assert.Single(body.Payments);
        Assert.Equal("bank_transfer", payment.Method);
        Assert.NotEmpty(body.Invoices);
        Assert.NotEmpty(body.PlanChanges);
        Assert.NotEmpty(body.Usage);
    }

    /// <summary>
    /// Xác nhận query `planChangeReason` lọc lịch sử đổi gói theo lý do nghiệp vụ.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_PlanChangeReasonFilter_ReturnsFilteredPlanChanges()
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateFixtureAsync(CreateBillingDetail(tenantId));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing?planChangeReason=manual_upgrade");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        var planChange = Assert.Single(body.PlanChanges);
        Assert.Equal("manual_upgrade", planChange.Reason);
        Assert.NotEmpty(body.Invoices);
        Assert.NotEmpty(body.Payments);
        Assert.NotEmpty(body.Usage);
    }

    /// <summary>
    /// Xác nhận query `planChangeDirection` lọc lịch sử đổi gói theo hướng nâng/hạ/gán ban đầu.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_PlanChangeDirectionFilter_ReturnsFilteredPlanChanges()
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateFixtureAsync(CreateBillingDetail(tenantId));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing?planChangeDirection=upgrade");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        var planChange = Assert.Single(body.PlanChanges);
        Assert.Equal("starter", planChange.FromPlanCode);
        Assert.Equal("growth", planChange.ToPlanCode);
        Assert.NotEmpty(body.Invoices);
        Assert.NotEmpty(body.Payments);
        Assert.NotEmpty(body.Usage);
    }

    /// <summary>
    /// Xác nhận query `planChangeWindow` lọc lịch sử đổi gói theo thời điểm đổi gói.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_PlanChangeWindowFilter_ReturnsFilteredPlanChanges()
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateFixtureAsync(CreateBillingDetail(tenantId));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing?planChangeWindow=last-30-days");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        var planChange = Assert.Single(body.PlanChanges);
        Assert.Equal("growth", planChange.ToPlanCode);
        Assert.NotEmpty(body.Invoices);
        Assert.NotEmpty(body.Payments);
        Assert.NotEmpty(body.Usage);
    }

    /// <summary>
    /// Xác nhận query `invoiceIssuedWindow` lọc invoice history theo ngày phát hành.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_InvoiceIssuedWindowFilter_ReturnsFilteredInvoices()
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateFixtureAsync(CreateBillingDetail(tenantId));
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing?invoiceIssuedWindow=last-30-days");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        var invoice = Assert.Single(body.Invoices);
        Assert.Equal("INV-READMODEL-001", invoice.InvoiceNumber);
        Assert.NotEmpty(body.Payments);
        Assert.NotEmpty(body.PlanChanges);
        Assert.NotEmpty(body.Usage);
    }

    /// <summary>
    /// Xác nhận Owner Super Admin đọc được chi tiết invoice trong đúng tenant.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingInvoice_ValidOwnerRole_ReturnsInvoiceDetail()
    {
        var tenantId = Guid.NewGuid();
        var billing = CreateBillingDetail(tenantId);
        var invoiceId = billing.Invoices.First().InvoiceId;
        await using var fixture = await CreateFixtureAsync(billing);
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/invoices/{invoiceId}");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingInvoiceDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(invoiceId, body.InvoiceId);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal("read-model", body.Source);
    }

    /// <summary>
    /// Xác nhận invoice detail thiếu Owner role bị chặn trước khi trả dữ liệu billing.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingInvoice_MissingOwnerRole_ReturnsForbidden()
    {
        var tenantId = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        await using var fixture = await CreateFixtureAsync(CreateBillingDetail(tenantId));

        using var response = await fixture.Client.GetAsync(
            $"/api/owner/tenants/{tenantId}/billing/invoices/{invoiceId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>
    /// Xác nhận Owner Super Admin đọc được chi tiết đổi gói trong đúng tenant.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingPlanChange_ValidOwnerRole_ReturnsPlanChangeDetail()
    {
        var tenantId = Guid.NewGuid();
        var billing = CreateBillingDetail(tenantId);
        var planChangeId = billing.PlanChanges.First().PlanChangeId;
        await using var fixture = await CreateFixtureAsync(billing);
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/plan-changes/{planChangeId}");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingPlanChangeDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(planChangeId, body.PlanChangeId);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal("read-model", body.Source);
    }

    /// <summary>
    /// Xác nhận Owner Super Admin đọc được chi tiết usage trong đúng tenant.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingUsage_ValidOwnerRole_ReturnsUsageDetail()
    {
        var tenantId = Guid.NewGuid();
        var billing = CreateBillingDetail(tenantId);
        var usageId = billing.Usage.First().UsageId;
        await using var fixture = await CreateFixtureAsync(billing);
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/usage/{usageId}");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingUsageDetailResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(usageId, body.UsageId);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal("read-model", body.Source);
    }

    /// <summary>
    /// Xác nhận thiếu Owner role bị chặn trước khi trả dữ liệu billing cross-tenant.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_MissingOwnerRole_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/owner/tenants/{tenantId}/billing");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>
    /// Xác nhận tenant id sai định dạng trả validation 400 thay vì rơi sang not found mơ hồ.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_MalformedTenantId_ReturnsBadRequest()
    {
        await using var fixture = await CreateFixtureAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/owner/tenants/not-a-guid/billing");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Xác nhận tenant hợp lệ nhưng chưa có read model billing trả 404 rõ ràng.
    /// </summary>
    [Fact]
    public async Task GetTenantBilling_MissingReadModel_ReturnsNotFound()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing");
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>
    /// Xac nhan Owner Super Admin tao duoc reminder operation intent qua Billing API.
    /// </summary>
    [Fact]
    public async Task CreateReminderRequest_ValidOwnerRole_ReturnsAcceptedOperation()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{tenantId}/billing/reminder-requests")
        {
            Content = JsonContent.Create(new TenantBillingOperationRequest(
                invoiceId,
                null,
                "Nhac tenant thanh toan invoice",
                "owner@clinic.local"))
        };
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<TenantBillingOperationResponse>();

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal("reminder", body.OperationType);
        Assert.Equal("queued", body.Status);
    }

    /// <summary>
    /// Xac nhan operation intent thieu reason tra validation 400.
    /// </summary>
    [Fact]
    public async Task CreateExportRequest_MissingReason_ReturnsBadRequest()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{tenantId}/billing/export-requests")
        {
            Content = JsonContent.Create(new TenantBillingOperationRequest(
                Guid.NewGuid(),
                null,
                "",
                "owner@clinic.local"))
        };
        request.Headers.Add("X-Owner-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<BillingFixture> CreateFixtureAsync(TenantBillingDetailResponse? response = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddBillingServiceApplication();
        builder.Services.AddSingleton<ITenantBillingReadModelRepository>(
            new StubBillingReadModelRepository(response));
        builder.Services.AddSingleton<ITenantBillingOperationRequestRepository>(
            new StubBillingOperationRequestRepository());
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        var app = builder.Build();

        app.UseRouting();
        app.MapTenantBillingEndpoints();

        await app.StartAsync();

        return new BillingFixture(app, app.GetTestClient());
    }

    private sealed record BillingFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }

    private sealed class StubBillingReadModelRepository : ITenantBillingReadModelRepository
    {
        private readonly TenantBillingDetailResponse? _response;

        public StubBillingReadModelRepository(TenantBillingDetailResponse? response)
        {
            _response = response;
        }

        public Task<TenantBillingDetailResponse?> GetTenantBillingAsync(
            Guid tenantId,
            IReadOnlyCollection<string>? paymentStatuses,
            IReadOnlyCollection<string>? paymentMethods,
            IReadOnlyCollection<string>? paymentWindows,
            IReadOnlyCollection<string>? paymentAmountBands,
            IReadOnlyCollection<string>? invoiceStatuses,
            IReadOnlyCollection<string>? invoiceDueStates,
            IReadOnlyCollection<string>? invoiceIssuedWindows,
            IReadOnlyCollection<string>? invoiceAmountBands,
            IReadOnlyCollection<string>? planChangeToPlanCodes,
            IReadOnlyCollection<string>? planChangeFromPlanCodes,
            IReadOnlyCollection<string>? planChangeReasons,
            IReadOnlyCollection<string>? planChangeDirections,
            IReadOnlyCollection<string>? planChangeWindows,
            IReadOnlyCollection<string>? usageMetrics,
            IReadOnlyCollection<string>? usageLimitStates,
            IReadOnlyCollection<string>? usageUnits,
            CancellationToken cancellationToken)
        {
            if (_response?.TenantId != tenantId)
            {
                return Task.FromResult<TenantBillingDetailResponse?>(null);
            }

            if ((paymentStatuses is null || paymentStatuses.Count == 0)
                && (paymentMethods is null || paymentMethods.Count == 0)
                && (paymentWindows is null || paymentWindows.Count == 0)
                && (paymentAmountBands is null || paymentAmountBands.Count == 0)
                && (invoiceStatuses is null || invoiceStatuses.Count == 0)
                && (invoiceDueStates is null || invoiceDueStates.Count == 0)
                && (invoiceIssuedWindows is null || invoiceIssuedWindows.Count == 0)
                && (invoiceAmountBands is null || invoiceAmountBands.Count == 0)
                && (planChangeToPlanCodes is null || planChangeToPlanCodes.Count == 0)
                && (planChangeFromPlanCodes is null || planChangeFromPlanCodes.Count == 0)
                && (planChangeReasons is null || planChangeReasons.Count == 0)
                && (planChangeDirections is null || planChangeDirections.Count == 0)
                && (planChangeWindows is null || planChangeWindows.Count == 0)
                && (usageMetrics is null || usageMetrics.Count == 0)
                && (usageLimitStates is null || usageLimitStates.Count == 0)
                && (usageUnits is null || usageUnits.Count == 0))
            {
                return Task.FromResult<TenantBillingDetailResponse?>(_response);
            }

            var filtered = _response with
            {
                Invoices = _response.Invoices
                    .Where(invoice => invoiceStatuses is null
                        || invoiceStatuses.Count == 0
                        || invoiceStatuses.Contains(invoice.Status, StringComparer.OrdinalIgnoreCase))
                    .Where(invoice => invoiceDueStates is null
                        || invoiceDueStates.Count == 0
                        || invoiceDueStates.Contains(GetInvoiceDueState(invoice), StringComparer.OrdinalIgnoreCase))
                    .Where(invoice => invoiceIssuedWindows is null
                        || invoiceIssuedWindows.Count == 0
                        || invoiceIssuedWindows.Contains(GetInvoiceIssuedWindow(invoice), StringComparer.OrdinalIgnoreCase))
                    .Where(invoice => invoiceAmountBands is null
                        || invoiceAmountBands.Count == 0
                        || invoiceAmountBands.Contains(GetInvoiceAmountBand(invoice), StringComparer.OrdinalIgnoreCase))
                    .ToList(),
                Payments = _response.Payments
                    .Where(payment => paymentStatuses is null
                        || paymentStatuses.Count == 0
                        || paymentStatuses.Contains(payment.Status, StringComparer.OrdinalIgnoreCase))
                    .Where(payment => paymentMethods is null
                        || paymentMethods.Count == 0
                        || paymentMethods.Contains(payment.Method, StringComparer.OrdinalIgnoreCase))
                    .Where(payment => paymentWindows is null
                        || paymentWindows.Count == 0
                        || paymentWindows.Contains(GetPaymentWindow(payment), StringComparer.OrdinalIgnoreCase))
                    .Where(payment => paymentAmountBands is null
                        || paymentAmountBands.Count == 0
                        || paymentAmountBands.Contains(GetPaymentAmountBand(payment), StringComparer.OrdinalIgnoreCase))
                    .ToList(),
                PlanChanges = _response.PlanChanges
                    .Where(change => planChangeToPlanCodes is null
                        || planChangeToPlanCodes.Count == 0
                        || planChangeToPlanCodes.Contains(change.ToPlanCode, StringComparer.OrdinalIgnoreCase))
                    .Where(change => planChangeFromPlanCodes is null
                        || planChangeFromPlanCodes.Count == 0
                        || planChangeFromPlanCodes.Contains(GetPlanChangeFromPlan(change), StringComparer.OrdinalIgnoreCase))
                    .Where(change => planChangeReasons is null
                        || planChangeReasons.Count == 0
                        || planChangeReasons.Contains(change.Reason, StringComparer.OrdinalIgnoreCase))
                    .Where(change => planChangeDirections is null
                        || planChangeDirections.Count == 0
                        || planChangeDirections.Contains(GetPlanChangeDirection(change), StringComparer.OrdinalIgnoreCase))
                    .Where(change => planChangeWindows is null
                        || planChangeWindows.Count == 0
                        || planChangeWindows.Contains(GetPlanChangeWindow(change), StringComparer.OrdinalIgnoreCase))
                    .ToList(),
                Usage = _response.Usage
                    .Where(metric => usageMetrics is null
                        || usageMetrics.Count == 0
                        || usageMetrics.Contains(metric.Metric, StringComparer.OrdinalIgnoreCase))
                    .Where(metric => usageLimitStates is null
                        || usageLimitStates.Count == 0
                        || usageLimitStates.Contains(GetUsageLimitState(metric), StringComparer.OrdinalIgnoreCase))
                    .Where(metric => usageUnits is null
                        || usageUnits.Count == 0
                        || usageUnits.Contains(metric.Unit.ToLowerInvariant(), StringComparer.OrdinalIgnoreCase))
                    .ToList()
            };
            return Task.FromResult<TenantBillingDetailResponse?>(filtered);
        }

        private static string GetUsageLimitState(TenantBillingUsageResponse metric)
        {
            if (metric.Limit is null)
            {
                return "unlimited";
            }

            return metric.Used > metric.Limit.Value ? "over-limit" : "within-limit";
        }

        private static string GetInvoiceDueState(TenantBillingInvoiceResponse invoice)
        {
            var today = new DateOnly(2026, 5, 28);
            if (invoice.DueDate < today)
            {
                return "past-due";
            }

            return invoice.DueDate <= today.AddDays(30) ? "due-soon" : "future-due";
        }

        private static string GetInvoiceIssuedWindow(TenantBillingInvoiceResponse invoice)
        {
            var today = new DateOnly(2026, 5, 28);
            if (invoice.IssuedDate >= today.AddDays(-30))
            {
                return "last-30-days";
            }

            return invoice.IssuedDate >= today.AddDays(-90) ? "days-31-90" : "older-than-90-days";
        }

        private static string GetInvoiceAmountBand(TenantBillingInvoiceResponse invoice)
        {
            if (invoice.Amount < 1000000m)
            {
                return "under-1m";
            }

            return invoice.Amount <= 5000000m ? "1m-5m" : "over-5m";
        }

        private static string GetPaymentWindow(TenantBillingPaymentResponse payment)
        {
            var today = new DateTimeOffset(2026, 5, 28, 0, 0, 0, TimeSpan.Zero);
            if (payment.PaidAt >= today.AddDays(-30))
            {
                return "last-30-days";
            }

            return payment.PaidAt >= today.AddDays(-90) ? "days-31-90" : "older-than-90-days";
        }

        private static string GetPaymentAmountBand(TenantBillingPaymentResponse payment)
        {
            if (payment.Amount < 1000000m)
            {
                return "under-1m";
            }

            return payment.Amount <= 5000000m ? "1m-5m" : "over-5m";
        }

        private static string GetPlanChangeFromPlan(TenantBillingPlanChangeResponse planChange)
        {
            return string.IsNullOrWhiteSpace(planChange.FromPlanCode) ? "initial" : planChange.FromPlanCode;
        }

        private static string GetPlanChangeDirection(TenantBillingPlanChangeResponse planChange)
        {
            if (string.IsNullOrWhiteSpace(planChange.FromPlanCode))
            {
                return "initial";
            }

            var fromRank = PlanRank(planChange.FromPlanCode);
            var toRank = PlanRank(planChange.ToPlanCode);
            if (fromRank == toRank)
            {
                return "same-plan";
            }

            return fromRank < toRank ? "upgrade" : "downgrade";
        }

        private static string GetPlanChangeWindow(TenantBillingPlanChangeResponse planChange)
        {
            var today = new DateTimeOffset(2026, 5, 28, 0, 0, 0, TimeSpan.Zero);
            if (planChange.ChangedAt >= today.AddDays(-30))
            {
                return "last-30-days";
            }

            return planChange.ChangedAt >= today.AddDays(-90) ? "days-31-90" : "older-than-90-days";
        }

        private static int PlanRank(string planCode)
        {
            return planCode.ToLowerInvariant() switch
            {
                "starter" => 1,
                "growth" => 2,
                "premium" => 3,
                "enterprise" => 4,
                _ => 0
            };
        }

        public Task<TenantBillingInvoiceDetailResponse?> GetTenantInvoiceAsync(
            Guid tenantId,
            Guid invoiceId,
            CancellationToken cancellationToken)
        {
            var invoice = _response?.Invoices.FirstOrDefault(item => item.InvoiceId == invoiceId);
            return Task.FromResult(invoice is null || _response?.TenantId != tenantId
                ? null
                : new TenantBillingInvoiceDetailResponse(
                    invoice.InvoiceId,
                    tenantId,
                    invoice.InvoiceNumber,
                    invoice.IssuedDate,
                    invoice.DueDate,
                    invoice.Amount,
                    invoice.Status,
                    _response.Source));
        }

        public Task<TenantBillingPaymentDetailResponse?> GetTenantPaymentAsync(
            Guid tenantId,
            Guid paymentId,
            CancellationToken cancellationToken)
        {
            var payment = _response?.Payments.FirstOrDefault(item => item.PaymentId == paymentId);
            return Task.FromResult(payment is null || _response?.TenantId != tenantId
                ? null
                : new TenantBillingPaymentDetailResponse(
                    payment.PaymentId,
                    tenantId,
                    payment.PaidAt,
                    payment.Amount,
                    payment.Method,
                    payment.Status,
                    $"payment:{payment.PaymentId:N}",
                    _response.Source));
        }

        public Task<TenantBillingPlanChangeDetailResponse?> GetTenantPlanChangeAsync(
            Guid tenantId,
            Guid planChangeId,
            CancellationToken cancellationToken)
        {
            var planChange = _response?.PlanChanges.FirstOrDefault(item => item.PlanChangeId == planChangeId);
            return Task.FromResult(planChange is null || _response?.TenantId != tenantId
                ? null
                : new TenantBillingPlanChangeDetailResponse(
                    planChange.PlanChangeId,
                    tenantId,
                    planChange.ChangedAt,
                    planChange.FromPlanCode,
                    planChange.ToPlanCode,
                    planChange.Reason,
                    _response.Source));
        }

        public Task<TenantBillingUsageDetailResponse?> GetTenantUsageAsync(
            Guid tenantId,
            Guid usageId,
            CancellationToken cancellationToken)
        {
            var usage = _response?.Usage.FirstOrDefault(item => item.UsageId == usageId);
            return Task.FromResult(usage is null || _response?.TenantId != tenantId
                ? null
                : new TenantBillingUsageDetailResponse(
                    usage.UsageId,
                    tenantId,
                    usage.Metric,
                    usage.Used,
                    usage.Limit,
                    usage.Unit,
                    _response.Source));
        }
    }

    private sealed class StubBillingOperationRequestRepository : ITenantBillingOperationRequestRepository
    {
        private readonly List<TenantBillingOperationResponse> _items = [];

        public Task<TenantBillingOperationResponse> CreateAsync(
            TenantBillingOperationCreateModel operation,
            CancellationToken cancellationToken)
        {
            var response = new TenantBillingOperationResponse(
                Guid.NewGuid(),
                operation.TenantId,
                operation.OperationType,
                "queued",
                operation.InvoiceId,
                operation.TargetPlanCode,
                operation.RequestedBy,
                operation.Reason,
                new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero));
            _items.Add(response);
            return Task.FromResult(response);
        }

        public Task<IReadOnlyCollection<TenantBillingOperationResponse>> ListAsync(
            Guid tenantId,
            int limit,
            string? status,
            string? operationType,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TenantBillingOperationResponse>>(
                _items
                    .Where(item => item.TenantId == tenantId)
                    .Where(item => status is null || item.Status == status)
                    .Where(item => operationType is null || item.OperationType == operationType)
                    .Take(limit)
                    .ToList());
        }

        public Task<TenantBillingOperationResponse?> GetAsync(
            Guid tenantId,
            Guid operationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(_items.SingleOrDefault(item =>
                item.TenantId == tenantId && item.OperationId == operationId));
        }

        public Task<TenantBillingOperationMetadataResponse?> GetMetadataAsync(
            Guid tenantId,
            Guid operationId,
            CancellationToken cancellationToken)
        {
            var item = _items.SingleOrDefault(entry => entry.TenantId == tenantId && entry.OperationId == operationId);
            return Task.FromResult(item is null
                ? null
                : new TenantBillingOperationMetadataResponse(operationId, tenantId, "{}", "test-stub"));
        }

        public Task<TenantBillingOperationResponse?> CancelOperationAsync(
            Guid tenantId,
            Guid operationId,
            string requestedBy,
            string reason,
            CancellationToken cancellationToken)
        {
            var item = _items.SingleOrDefault(entry => entry.TenantId == tenantId && entry.OperationId == operationId);
            return Task.FromResult(item is null ? null : item with { Status = "cancelled" });
        }

        public Task<TenantBillingOperationResponse?> RetryOperationAsync(
            Guid tenantId,
            Guid operationId,
            string requestedBy,
            string reason,
            CancellationToken cancellationToken)
        {
            var item = _items.SingleOrDefault(entry => entry.TenantId == tenantId && entry.OperationId == operationId);
            return Task.FromResult(item is null ? null : item with { Status = "queued" });
        }

        public Task<TenantBillingOperationSummaryResponse> GetSummaryAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            var items = _items.Where(item => item.TenantId == tenantId).ToList();
            return Task.FromResult(new TenantBillingOperationSummaryResponse(
                tenantId,
                items.Count,
                items.Count(item => item.Status == "queued"),
                items.Count(item => item.Status == "processing"),
                items.Count(item => item.Status == "completed"),
                items.Count(item => item.Status == "failed"),
                items.Count(item => item.Status == "cancelled"),
                items.Where(item => item.Status == "queued").Select(item => item.CreatedAtUtc).DefaultIfEmpty().Min(),
                items.Where(item => item.Status == "failed").Select(item => item.CreatedAtUtc).DefaultIfEmpty().Max(),
                items.Where(item => item.Status == "completed").Select(item => item.CreatedAtUtc).DefaultIfEmpty().Max(),
                "test-stub"));
        }

        public Task<IReadOnlyCollection<TenantBillingRefundLedgerResponse>> ListRefundLedgerAsync(
            Guid tenantId,
            int limit,
            string? status,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TenantBillingRefundLedgerResponse>>([]);
        }

        public Task<TenantBillingRefundLedgerSummaryResponse> GetRefundLedgerSummaryAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new TenantBillingRefundLedgerSummaryResponse(
                tenantId,
                0,
                0,
                0,
                0,
                0,
                0,
                0m,
                0m,
                0m,
                null,
                null,
                null,
                "test-stub"));
        }

        public Task<TenantBillingRefundLedgerResponse?> GetRefundLedgerAsync(
            Guid tenantId,
            Guid refundLedgerId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<TenantBillingRefundLedgerResponse?>(null);
        }

        public Task<IReadOnlyCollection<TenantBillingRefundProviderOutboxResponse>> ListRefundProviderOutboxAsync(
            Guid tenantId,
            int limit,
            string? status,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyCollection<TenantBillingRefundProviderOutboxResponse>>([]);
        }

        public Task<TenantBillingRefundProviderOutboxSummaryResponse> GetRefundProviderOutboxSummaryAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new TenantBillingRefundProviderOutboxSummaryResponse(
                tenantId,
                0,
                0,
                0,
                0,
                0,
                0,
                null,
                null,
                "test-stub"));
        }

        public Task<TenantBillingRefundProviderOutboxDetailResponse?> GetRefundProviderOutboxAsync(
            Guid tenantId,
            Guid outboxId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<TenantBillingRefundProviderOutboxDetailResponse?>(null);
        }

        public Task<TenantBillingRefundProviderOutboxDetailResponse?> RetryRefundProviderOutboxAsync(
            Guid tenantId,
            Guid outboxId,
            string requestedBy,
            string reason,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<TenantBillingRefundProviderOutboxDetailResponse?>(null);
        }

        public Task<TenantBillingRefundProviderOutboxDetailResponse?> CancelRefundProviderOutboxAsync(
            Guid tenantId,
            Guid outboxId,
            string requestedBy,
            string reason,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<TenantBillingRefundProviderOutboxDetailResponse?>(null);
        }
    }

    private static TenantBillingDetailResponse CreateBillingDetail(Guid tenantId)
    {
        return new TenantBillingDetailResponse(
            tenantId,
            "growth",
            "Growth",
            2990000m,
            590000m,
            new DateOnly(2026, 6, 1),
            [
                new TenantBillingInvoiceResponse(
                    Guid.Parse("aaaaaaaa-1111-4222-8333-bbbbbbbbbbbb"),
                    "INV-READMODEL-001",
                    new DateOnly(2026, 5, 1),
                    new DateOnly(2026, 5, 31),
                    2990000m,
                    "open")
            ],
            [
                new TenantBillingPaymentResponse(
                    Guid.Parse("cccccccc-1111-4222-8333-dddddddddddd"),
                    new DateTimeOffset(2026, 4, 20, 9, 0, 0, TimeSpan.Zero),
                    2400000m,
                    "bank_transfer",
                    "settled")
            ],
            [
                new TenantBillingPlanChangeResponse(
                    Guid.Parse("eeeeeeee-1111-4222-8333-ffffffffffff"),
                    new DateTimeOffset(2026, 4, 1, 9, 0, 0, TimeSpan.Zero),
                    "starter",
                    "growth",
                    "manual_upgrade")
            ],
            [
                new TenantBillingUsageResponse(
                    Guid.Parse("99999999-1111-4222-8333-aaaaaaaaaaaa"),
                    "active_staff",
                    12,
                    30,
                    "users"),
                new TenantBillingUsageResponse(
                    Guid.Parse("88888888-1111-4222-8333-bbbbbbbbbbbb"),
                    "api_calls",
                    4500,
                    20000,
                    "calls"),
                new TenantBillingUsageResponse(
                    Guid.Parse("77777777-1111-4222-8333-cccccccccccc"),
                    "storage_gb",
                    75,
                    50,
                    "GB")
            ],
            "read-model");
    }
}
