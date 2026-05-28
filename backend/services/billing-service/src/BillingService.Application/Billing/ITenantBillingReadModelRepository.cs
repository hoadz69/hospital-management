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
    /// <param name="paymentStatuses">Danh sách trạng thái payment đã normalize để lọc, null để đọc mọi trạng thái.</param>
    /// <param name="paymentMethods">Danh sách phương thức payment đã normalize để lọc, null để đọc mọi phương thức.</param>
    /// <param name="paymentWindows">Danh sách khoảng thời gian payment đã normalize, null để đọc mọi thời điểm thanh toán.</param>
    /// <param name="paymentAmountBands">Danh sách nhóm số tiền payment đã normalize, null để đọc mọi số tiền.</param>
    /// <param name="invoiceStatuses">Danh sách trạng thái invoice đã normalize để lọc, null để đọc mọi trạng thái.</param>
    /// <param name="invoiceDueStates">Danh sách nhóm ngày đến hạn invoice đã normalize, null để đọc mọi ngày đến hạn.</param>
    /// <param name="invoiceIssuedWindows">Danh sách khoảng thời gian phát hành invoice đã normalize, null để đọc mọi ngày phát hành.</param>
    /// <param name="invoiceAmountBands">Danh sách nhóm số tiền invoice đã normalize, null để đọc mọi số tiền invoice.</param>
    /// <param name="planChangeToPlanCodes">Danh sách mã gói đích đã normalize để lọc lịch sử đổi gói, null để đọc mọi gói đích.</param>
    /// <param name="planChangeFromPlanCodes">Danh sách mã gói nguồn đã normalize để lọc lịch sử đổi gói, null để đọc mọi gói nguồn.</param>
    /// <param name="planChangeReasons">Danh sách lý do đổi gói đã normalize để lọc lịch sử đổi gói, null để đọc mọi lý do.</param>
    /// <param name="planChangeDirections">Danh sách hướng đổi gói đã normalize để lọc lịch sử đổi gói, null để đọc mọi hướng.</param>
    /// <param name="planChangeWindows">Danh sách khoảng thời gian đổi gói đã normalize, null để đọc mọi thời gian đổi gói.</param>
    /// <param name="usageMetrics">Danh sách metric usage đã normalize để lọc snapshot usage, null để đọc mọi metric.</param>
    /// <param name="usageLimitStates">Danh sách trạng thái giới hạn usage đã normalize, null để đọc mọi trạng thái giới hạn.</param>
    /// <param name="usageUnits">Danh sách đơn vị usage đã normalize để lọc snapshot usage, null để đọc mọi đơn vị.</param>
    /// <param name="cancellationToken">Token hủy truy vấn từ request hiện tại.</param>
    /// <returns>Snapshot billing nếu đã có read model; trả về null khi tenant chưa được seed/persist billing.</returns>
    Task<TenantBillingDetailResponse?> GetTenantBillingAsync(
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
        CancellationToken cancellationToken);

    /// <summary>
    /// Tìm chi tiết hóa đơn của một tenant để Owner Admin xem read model provider-free.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hóa đơn cần đọc.</param>
    /// <param name="invoiceId">Dinh danh hóa đơn cần đọc trong tenant scope.</param>
    /// <param name="cancellationToken">Token hủy truy vấn từ request hiện tại.</param>
    /// <returns>Chi tiết hóa đơn nếu tồn tại trong tenant scope; null nếu không có row phù hợp.</returns>
    Task<TenantBillingInvoiceDetailResponse?> GetTenantInvoiceAsync(
        Guid tenantId,
        Guid invoiceId,
        CancellationToken cancellationToken);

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

    /// <summary>
    /// Tìm chi tiết lịch sử đổi gói của một tenant để Owner Admin xem read model provider-free.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu lịch sử đổi gói cần đọc.</param>
    /// <param name="planChangeId">Dinh danh row lịch sử đổi gói cần đọc trong tenant scope.</param>
    /// <param name="cancellationToken">Token hủy truy vấn từ request hiện tại.</param>
    /// <returns>Chi tiết đổi gói nếu tồn tại trong tenant scope; null nếu không có row phù hợp.</returns>
    Task<TenantBillingPlanChangeDetailResponse?> GetTenantPlanChangeAsync(
        Guid tenantId,
        Guid planChangeId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Tìm chi tiết usage snapshot của một tenant để Owner Admin xem read model provider-free.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu usage snapshot cần đọc.</param>
    /// <param name="usageId">Dinh danh usage snapshot cần đọc trong tenant scope.</param>
    /// <param name="cancellationToken">Token hủy truy vấn từ request hiện tại.</param>
    /// <returns>Chi tiết usage nếu tồn tại trong tenant scope; null nếu không có row phù hợp.</returns>
    Task<TenantBillingUsageDetailResponse?> GetTenantUsageAsync(
        Guid tenantId,
        Guid usageId,
        CancellationToken cancellationToken);
}
