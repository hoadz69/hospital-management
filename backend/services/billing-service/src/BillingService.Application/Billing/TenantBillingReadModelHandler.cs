using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Billing;

namespace BillingService.Application.Billing;

/// <summary>
/// Handler tao read model billing read-only cho Owner Admin trong slice contract-stub dau tien.
/// </summary>
public sealed class TenantBillingReadModelHandler
{
    private static readonly DateOnly StubIssuedDate = new(2026, 5, 1);
    private static readonly DateOnly StubDueDate = new(2026, 5, 31);
    private static readonly DateOnly StubNextInvoiceDate = new(2026, 6, 1);
    private static readonly DateTimeOffset StubPaidAt = new(2026, 4, 20, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset StubPlanChangedAt = new(2026, 4, 1, 9, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Lay snapshot billing cua mot tenant ma khong truy private schema cua service khac.
    /// </summary>
    /// <param name="tenantId">Tenant can xem billing snapshot.</param>
    /// <param name="cancellationToken">Token huy request tu API boundary.</param>
    /// <returns>Billing snapshot thanh cong hoac loi validation khi tenant id khong hop le.</returns>
    public Task<Result<TenantBillingDetailResponse>> GetTenantBillingAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            var error = new Error(
                "billing.validation",
                "Tenant id is required for billing read model.",
                new Dictionary<string, string[]>
                {
                    ["tenantId"] = ["Tenant id must be a non-empty GUID."]
                });
            return Task.FromResult(Result<TenantBillingDetailResponse>.Failure(error));
        }

        cancellationToken.ThrowIfCancellationRequested();

        var response = new TenantBillingDetailResponse(
            tenantId,
            "growth",
            "Growth",
            2990000m,
            590000m,
            StubNextInvoiceDate,
            [
                new TenantBillingInvoiceResponse(
                    DeterministicGuid(tenantId, 1),
                    $"INV-{tenantId.ToString("N")[..8].ToUpperInvariant()}-001",
                    StubIssuedDate,
                    StubDueDate,
                    2990000m,
                    "open")
            ],
            [
                new TenantBillingPaymentResponse(
                    DeterministicGuid(tenantId, 2),
                    StubPaidAt,
                    2400000m,
                    "bank_transfer",
                    "settled")
            ],
            [
                new TenantBillingPlanChangeResponse(
                    StubPlanChangedAt,
                    "starter",
                    "growth",
                    "owner_admin_contract_stub")
            ],
            [
                new TenantBillingUsageResponse("active_staff", 12, 30, "users"),
                new TenantBillingUsageResponse("monthly_appointments", 486, 2000, "appointments")
            ],
            "contract-stub");

        return Task.FromResult(Result<TenantBillingDetailResponse>.Success(response));
    }

    private static Guid DeterministicGuid(Guid tenantId, byte salt)
    {
        var bytes = tenantId.ToByteArray();
        bytes[^1] ^= salt;
        return new Guid(bytes);
    }
}
