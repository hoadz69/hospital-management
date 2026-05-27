using ClinicSaaS.Contracts.Billing;

namespace BillingService.Application.Billing;

/// <summary>
/// Port đọc billing read model do Billing Service sở hữu cho màn Owner Admin.
/// </summary>
public interface ITenantBillingReadModelRepository
{
    /// <summary>
    /// Tìm snapshot billing read-only của một tenant trong read model Billing Service.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc dữ liệu billing.</param>
    /// <param name="cancellationToken">Token hủy truy vấn từ request hiện tại.</param>
    /// <returns>Snapshot billing nếu đã có read model; trả về null khi tenant chưa được seed/persist billing.</returns>
    Task<TenantBillingDetailResponse?> GetTenantBillingAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>
    /// Tìm chi tiết thanh toán của một tenant để Owner Admin xem receipt provider-free.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu thanh toán cần đọc.</param>
    /// <param name="paymentId">Dinh danh thanh toán cần đọc trong tenant scope.</param>
    /// <param name="cancellationToken">Token hủy truy vấn từ request hiện tại.</param>
    /// <returns>Chi tiết thanh toán nếu tồn tại trong tenant scope; null nếu không có row phù hợp.</returns>
    Task<TenantBillingPaymentDetailResponse?> GetTenantPaymentAsync(
        Guid tenantId,
        Guid paymentId,
        CancellationToken cancellationToken);
}
