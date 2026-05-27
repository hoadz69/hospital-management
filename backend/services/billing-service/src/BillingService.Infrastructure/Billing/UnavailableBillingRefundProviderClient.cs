using BillingService.Application.Billing;

namespace BillingService.Infrastructure.Billing;

/// <summary>
/// Provider placeholder an toàn cho đến khi payment provider thật được cấu hình ở slice riêng.
/// </summary>
public sealed class UnavailableBillingRefundProviderClient : IBillingRefundProviderClient
{
    /// <inheritdoc />
    public Task<BillingRefundProviderResult> RefundAsync(
        BillingRefundProviderWorkItem item,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(BillingRefundProviderResult.Failure(
            "billing_refund_provider.unconfigured",
            "Billing refund provider is not configured."));
    }
}
