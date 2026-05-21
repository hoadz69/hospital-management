using BillingService.Application.Billing;
using Xunit;

namespace BillingService.Tests;

/// <summary>
/// Unit test cho read model billing tenant ở phạm vi Owner Admin.
/// </summary>
public sealed class TenantBillingReadModelHandlerTests
{
    /// <summary>
    /// Xác nhận handler trả snapshot read-only ổn định cho tenant hợp lệ.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_ValidTenant_ReturnsReadOnlySnapshot()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler();

        var result = await handler.GetTenantBillingAsync(tenantId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal("contract-stub", result.Value.Source);
        Assert.NotEmpty(result.Value.PlanName);
        Assert.True(result.Value.Mrr > 0);
        Assert.NotEmpty(result.Value.Invoices);
        Assert.NotEmpty(result.Value.Payments);
        Assert.NotEmpty(result.Value.PlanChanges);
        Assert.NotEmpty(result.Value.Usage);
    }

    /// <summary>
    /// Xác nhận contract-stub trả dữ liệu ổn định để UI/API smoke không phụ thuộc thời gian chạy test.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_SameTenant_ReturnsDeterministicSnapshot()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var handler = new TenantBillingReadModelHandler();

        var first = await handler.GetTenantBillingAsync(tenantId, CancellationToken.None);
        var second = await handler.GetTenantBillingAsync(tenantId, CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(first.Value!.NextInvoiceDate, second.Value!.NextInvoiceDate);
        Assert.Equal(first.Value.Invoices.Single().IssuedDate, second.Value!.Invoices.Single().IssuedDate);
        Assert.Equal(first.Value.Payments.Single().PaidAt, second.Value.Payments.Single().PaidAt);
        Assert.Equal(first.Value.PlanChanges.Single().ChangedAt, second.Value.PlanChanges.Single().ChangedAt);
    }

    /// <summary>
    /// Xác nhận handler không nhận tenant rỗng để tránh dữ liệu cross-tenant mơ hồ.
    /// </summary>
    [Fact]
    public async Task GetTenantBillingAsync_EmptyTenant_ReturnsValidation()
    {
        var handler = new TenantBillingReadModelHandler();

        var result = await handler.GetTenantBillingAsync(Guid.Empty, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("billing.validation", result.Error.Code);
        Assert.Contains("tenantId", result.Error.Details!.Keys);
    }
}
