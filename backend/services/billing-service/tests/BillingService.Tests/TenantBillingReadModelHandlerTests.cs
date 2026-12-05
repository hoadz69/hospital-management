using BillingService.Application.Billing;
using ClinicSaaS.Contracts.Billing;
using Xunit;

namespace BillingService.Tests;

/// <summary>
/// Unit test cho read model billing tenant ở phạm vi Owner Admin.
/// </summary>
public sealed class TenantBillingReadModelHandlerTests
{
    /// <summary>
    /// Xác nhận handler trả read model lấy từ repository thay vì dữ liệu contract-stub hardcoded.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_RepositoryHasReadModel_ReturnsPersistedReadModel()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal("read-model", result.Value.Source);
        Assert.Equal("enterprise", result.Value.PlanCode);
        Assert.Equal("Enterprise", result.Value.PlanName);
        Assert.Equal(7900000m, result.Value.Mrr);
        Assert.Equal(1200000m, result.Value.Outstanding);
        Assert.NotEmpty(result.Value.Invoices);
        Assert.NotEmpty(result.Value.Payments);
        Assert.NotEmpty(result.Value.PlanChanges);
        Assert.NotEmpty(result.Value.Usage);
    }

    /// <summary>
    /// Xác nhận usage metric filter chỉ thu hẹp snapshot usage và không ảnh hưởng các danh sách billing khác.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_UsageMetricFilter_ReturnsRequestedMetricOnly()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, null, null, null, "active_staff", null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var usage = Assert.Single(result.Value!.Usage);
        Assert.Equal("active_staff", usage.Metric);
        Assert.NotEmpty(result.Value.Invoices);
        Assert.NotEmpty(result.Value.Payments);
        Assert.NotEmpty(result.Value.PlanChanges);
    }

    /// <summary>
    /// Xác nhận metric usage có ký tự ngoài whitelist bị chặn trước khi truy vấn repository.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvalidUsageMetric_ReturnsValidation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, null, null, null, "active/staff", null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("usageMetric", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận payment method filter chỉ thu hẹp lịch sử thanh toán và giữ các danh sách billing khác.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_PaymentMethodFilter_ReturnsRequestedMethodOnly()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantBillingAsync(tenantId, null, "bank_transfer", null, null, null, null, null, null, null, null, null, null, null, null, null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var payment = Assert.Single(result.Value!.Payments);
        Assert.Equal("bank_transfer", payment.Method);
        Assert.NotEmpty(result.Value.Invoices);
        Assert.NotEmpty(result.Value.PlanChanges);
        Assert.NotEmpty(result.Value.Usage);
    }

    /// <summary>
    /// Xác nhận payment method có ký tự ngoài whitelist bị chặn trước khi truy vấn repository.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvalidPaymentMethod_ReturnsValidation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(tenantId, null, "bank/transfer", null, null, null, null, null, null, null, null, null, null, null, null, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("paymentMethod", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận payment window filter chỉ thu hẹp lịch sử thanh toán và giữ các danh sách billing khác.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_PaymentWindowFilter_ReturnsRecentPaymentsOnly()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, "last-30-days", null, null, null, null, null, null, null, null, null, null, null, null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var payment = Assert.Single(result.Value!.Payments);
        Assert.Equal("bank_transfer", payment.Method);
        Assert.NotEmpty(result.Value.Invoices);
        Assert.NotEmpty(result.Value.PlanChanges);
        Assert.NotEmpty(result.Value.Usage);
    }

    /// <summary>
    /// Xác nhận payment window không thuộc whitelist bị chặn bằng validation rõ ràng.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvalidPaymentWindow_ReturnsValidation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, "this-week", null, null, null, null, null, null, null, null, null, null, null, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("paymentWindow", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận payment amount-band filter chỉ thu hẹp lịch sử thanh toán và giữ các danh sách billing khác.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_PaymentAmountBandFilter_ReturnsLargePaymentsOnly()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, "over-5m", null, null, null, null, null, null, null, null, null, null, null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var payment = Assert.Single(result.Value!.Payments);
        Assert.Equal(6700000m, payment.Amount);
        Assert.NotEmpty(result.Value.Invoices);
        Assert.NotEmpty(result.Value.PlanChanges);
        Assert.NotEmpty(result.Value.Usage);
    }

    /// <summary>
    /// Xác nhận payment amount-band không thuộc whitelist bị chặn bằng validation rõ ràng.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvalidPaymentAmountBand_ReturnsValidation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, "tiny", null, null, null, null, null, null, null, null, null, null, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("paymentAmountBand", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận invoice due-state filter chỉ thu hẹp danh sách hóa đơn và giữ các danh sách billing khác.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvoiceDueStateFilter_ReturnsRequestedDueWindowOnly()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, "future-due", null, null, null, null, null, null, null, null, null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var invoice = Assert.Single(result.Value!.Invoices);
        Assert.Equal("INV-READMODEL-001", invoice.InvoiceNumber);
        Assert.NotEmpty(result.Value.Payments);
        Assert.NotEmpty(result.Value.PlanChanges);
        Assert.NotEmpty(result.Value.Usage);
    }

    /// <summary>
    /// Xác nhận invoice due-state không thuộc whitelist bị chặn bằng validation rõ ràng.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvalidInvoiceDueState_ReturnsValidation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, "stale", null, null, null, null, null, null, null, null, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("invoiceDueState", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận invoice issued-window filter chỉ thu hẹp danh sách hóa đơn theo ngày phát hành.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvoiceIssuedWindowFilter_ReturnsRequestedIssuedWindowOnly()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, "last-30-days", null, null, null, null, null, null, null, null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var invoice = Assert.Single(result.Value!.Invoices);
        Assert.Equal("INV-READMODEL-001", invoice.InvoiceNumber);
        Assert.NotEmpty(result.Value.Payments);
        Assert.NotEmpty(result.Value.PlanChanges);
        Assert.NotEmpty(result.Value.Usage);
    }

    /// <summary>
    /// Xác nhận invoice issued-window không thuộc whitelist bị chặn bằng validation rõ ràng.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvalidInvoiceIssuedWindow_ReturnsValidation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, "this-quarter", null, null, null, null, null, null, null, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("invoiceIssuedWindow", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận usage limit-state filter chỉ trả metric vượt giới hạn đã persist trong read model.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_UsageLimitStateFilter_ReturnsOverLimitMetricsOnly()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, null, null, null, null, "over-limit", null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var usage = Assert.Single(result.Value!.Usage);
        Assert.Equal("storage_gb", usage.Metric);
    }

    /// <summary>
    /// Xác nhận usage limit-state không thuộc whitelist bị chặn bằng validation rõ ràng.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvalidUsageLimitState_ReturnsValidation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, null, null, null, null, "critical", null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("usageLimitState", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận usage unit filter chỉ trả metric có đơn vị đã chọn trong read model.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_UsageUnitFilter_ReturnsRequestedUnitOnly()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, "gb", CancellationToken.None);

        Assert.True(result.IsSuccess);
        var usage = Assert.Single(result.Value!.Usage);
        Assert.Equal("storage_gb", usage.Metric);
        Assert.Equal("GB", usage.Unit);
    }

    /// <summary>
    /// Xác nhận usage unit không thuộc whitelist bị chặn bằng validation rõ ràng.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvalidUsageUnit_ReturnsValidation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, "minutes", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("usageUnit", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận plan-change source-plan filter chỉ thu hẹp lịch sử đổi gói và giữ các danh sách khác.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_PlanChangeFromPlanFilter_ReturnsRequestedSourcePlanOnly()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, "growth", null, null, null, null, null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var planChange = Assert.Single(result.Value!.PlanChanges);
        Assert.Equal("growth", planChange.FromPlanCode);
        Assert.NotEmpty(result.Value.Invoices);
        Assert.NotEmpty(result.Value.Payments);
        Assert.NotEmpty(result.Value.Usage);
    }

    /// <summary>
    /// Xác nhận plan-change source-plan không thuộc whitelist bị chặn bằng validation rõ ràng.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvalidPlanChangeFromPlan_ReturnsValidation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, "legacy", null, null, null, null, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("planChangeFromPlan", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận plan-change reason filter chỉ thu hẹp lịch sử đổi gói và giữ các danh sách khác.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_PlanChangeReasonFilter_ReturnsRequestedReasonOnly()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, "manual_upgrade", null, null, null, null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var planChange = Assert.Single(result.Value!.PlanChanges);
        Assert.Equal("manual_upgrade", planChange.Reason);
        Assert.NotEmpty(result.Value.Invoices);
        Assert.NotEmpty(result.Value.Payments);
        Assert.NotEmpty(result.Value.Usage);
    }

    /// <summary>
    /// Xác nhận plan-change reason có ký tự ngoài whitelist bị chặn trước khi truy vấn repository.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvalidPlanChangeReason_ReturnsValidation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, "manual/upgrade", null, null, null, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("planChangeReason", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận plan-change direction filter chỉ trả các lần nâng gói đã persist trong read model.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_PlanChangeDirectionFilter_ReturnsUpgradeOnly()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, null, "upgrade", null, null, null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var planChange = Assert.Single(result.Value!.PlanChanges);
        Assert.Equal("growth", planChange.FromPlanCode);
        Assert.Equal("enterprise", planChange.ToPlanCode);
        Assert.NotEmpty(result.Value.Invoices);
        Assert.NotEmpty(result.Value.Payments);
        Assert.NotEmpty(result.Value.Usage);
    }

    /// <summary>
    /// Xác nhận direction không thuộc whitelist bị chặn bằng validation rõ ràng.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvalidPlanChangeDirection_ReturnsValidation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, null, "sideways", null, null, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("planChangeDirection", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận plan-change window filter chỉ thu hẹp lịch sử đổi gói theo thời điểm đổi gói.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_PlanChangeWindowFilter_ReturnsRequestedChangedWindowOnly()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, null, null, "last-30-days", null, null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var planChange = Assert.Single(result.Value!.PlanChanges);
        Assert.Equal("enterprise", planChange.ToPlanCode);
        Assert.NotEmpty(result.Value.Invoices);
        Assert.NotEmpty(result.Value.Payments);
        Assert.NotEmpty(result.Value.Usage);
    }

    /// <summary>
    /// Xác nhận plan-change window không thuộc whitelist bị chặn bằng validation rõ ràng.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_InvalidPlanChangeWindow_ReturnsValidation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, null, null, "this-quarter", null, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("planChangeWindow", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận chi tiết hóa đơn chỉ được đọc khi invoice nằm trong tenant scope.
    /// </summary>
    [Fact]
    public async Task GetTenantInvoiceAsync_RepositoryHasInvoice_ReturnsTenantScopedInvoice()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var invoiceId = Guid.Parse("aaaaaaaa-1111-4222-8333-bbbbbbbbbbbb");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantInvoiceAsync(tenantId, invoiceId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(invoiceId, result.Value!.InvoiceId);
        Assert.Equal(tenantId, result.Value.TenantId);
        Assert.Equal("INV-READMODEL-001", result.Value.InvoiceNumber);
        Assert.Equal("read-model", result.Value.Source);
    }

    /// <summary>
    /// Xác nhận invoice id rỗng bị chặn trước khi truy vấn repository.
    /// </summary>
    [Fact]
    public async Task GetTenantInvoiceAsync_EmptyInvoice_ReturnsValidation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantInvoiceAsync(tenantId, Guid.Empty, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("invoiceId", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận chi tiết đổi gói chỉ được đọc khi row nằm trong tenant scope.
    /// </summary>
    [Fact]
    public async Task GetTenantPlanChangeAsync_RepositoryHasPlanChange_ReturnsTenantScopedPlanChange()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var planChangeId = Guid.Parse("eeeeeeee-1111-4222-8333-ffffffffffff");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantPlanChangeAsync(tenantId, planChangeId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(planChangeId, result.Value!.PlanChangeId);
        Assert.Equal(tenantId, result.Value.TenantId);
        Assert.Equal("growth", result.Value.FromPlanCode);
        Assert.Equal("enterprise", result.Value.ToPlanCode);
        Assert.Equal("read-model", result.Value.Source);
    }

    /// <summary>
    /// Xác nhận chi tiết usage chỉ được đọc khi snapshot nằm trong tenant scope.
    /// </summary>
    [Fact]
    public async Task GetTenantUsageAsync_RepositoryHasUsage_ReturnsTenantScopedUsage()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var usageId = Guid.Parse("99999999-1111-4222-8333-aaaaaaaaaaaa");
        var expected = TenantBillingReadModelFactory.Create(tenantId, "read-model");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(expected));

        var result = await handler.GetTenantUsageAsync(tenantId, usageId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(usageId, result.Value!.UsageId);
        Assert.Equal(tenantId, result.Value.TenantId);
        Assert.Equal("active_staff", result.Value.Metric);
        Assert.Equal("read-model", result.Value.Source);
    }

    /// <summary>
    /// Xác nhận tenant hợp lệ nhưng chưa có read model trả lỗi not found rõ ràng.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_RepositoryMissingReadModel_ReturnsNotFound()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(tenantId, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.not_found", result.Error.Code);
    }

    /// <summary>
    /// Xác nhận handler không nhận tenant rỗng để tránh dữ liệu cross-tenant mơ hồ.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_EmptyTenant_ReturnsValidation()
    {
        var handler = new TenantBillingReadModelHandler(new StubBillingReadModelRepository(null));

        var result = await handler.GetTenantBillingAsync(Guid.Empty, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("tenantId", result.Error.Details!.Keys);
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

    private static class TenantBillingReadModelFactory
    {
        public static TenantBillingDetailResponse Create(Guid tenantId, string source)
        {
            return new TenantBillingDetailResponse(
                tenantId,
                "enterprise",
                "Enterprise",
                7900000m,
                1200000m,
                new DateOnly(2026, 7, 1),
                [
                    new TenantBillingInvoiceResponse(
                        Guid.Parse("aaaaaaaa-1111-4222-8333-bbbbbbbbbbbb"),
                        "INV-READMODEL-001",
                        new DateOnly(2026, 6, 1),
                        new DateOnly(2026, 6, 30),
                        7900000m,
                        "open")
                ],
                [
                    new TenantBillingPaymentResponse(
                        Guid.Parse("cccccccc-1111-4222-8333-dddddddddddd"),
                        new DateTimeOffset(2026, 5, 20, 9, 0, 0, TimeSpan.Zero),
                        6700000m,
                        "bank_transfer",
                        "settled")
                ],
                [
                    new TenantBillingPlanChangeResponse(
                        Guid.Parse("eeeeeeee-1111-4222-8333-ffffffffffff"),
                        new DateTimeOffset(2026, 5, 1, 9, 0, 0, TimeSpan.Zero),
                        "growth",
                        "enterprise",
                        "manual_upgrade")
                ],
                [
                    new TenantBillingUsageResponse(
                        Guid.Parse("99999999-1111-4222-8333-aaaaaaaaaaaa"),
                        "active_staff",
                        26,
                        100,
                        "users"),
                    new TenantBillingUsageResponse(
                        Guid.Parse("88888888-1111-4222-8333-bbbbbbbbbbbb"),
                        "api_calls",
                        12000,
                        50000,
                        "calls"),
                    new TenantBillingUsageResponse(
                        Guid.Parse("77777777-1111-4222-8333-cccccccccccc"),
                        "storage_gb",
                        75,
                        50,
                        "GB"),
                    new TenantBillingUsageResponse(
                        Guid.Parse("66666666-1111-4222-8333-dddddddddddd"),
                        "modules_enabled",
                        8,
                        null,
                        "modules")
                ],
                source);
        }
    }
}
