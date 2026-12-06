using ClinicSaaS.Contracts.Billing;

namespace BillingService.Application.ClinicBilling;

/// <summary>
/// Repository quản lý hóa đơn, thanh toán, hoàn tiền và doanh thu thu ngân cấp phòng khám theo tenant.
/// </summary>
public interface IClinicBillingRepository
{
    /// <summary>
    /// Liệt kê hóa đơn bệnh nhân theo tenant với bộ lọc trạng thái, tìm kiếm và giới hạn.
    /// </summary>
    Task<IReadOnlyList<ClinicInvoiceResponse>> ListInvoicesAsync(
        Guid tenantId,
        string? status,
        string? search,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>
    /// Lấy chi tiết một hóa đơn bệnh nhân trong phạm vi tenant.
    /// </summary>
    Task<ClinicInvoiceResponse?> GetInvoiceAsync(
        Guid tenantId,
        Guid invoiceId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Tạo mới hóa đơn bệnh nhân trong phạm vi tenant.
    /// </summary>
    Task<ClinicInvoiceResponse> CreateInvoiceAsync(
        CreateClinicInvoiceModel model,
        CancellationToken cancellationToken);

    /// <summary>
    /// Liệt kê các giao dịch thanh toán bệnh nhân theo tenant.
    /// </summary>
    Task<IReadOnlyList<ClinicPaymentResponse>> ListPaymentsAsync(
        Guid tenantId,
        string? status,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>
    /// Thu tiền cho hóa đơn trong một transaction: ghi nhận thanh toán, tính lại <c>paid_vnd</c> và cập nhật trạng thái hóa đơn.
    /// </summary>
    Task<ClinicPaymentSettlementOperationResult> CollectPaymentAsync(
        CollectClinicPaymentModel model,
        CancellationToken cancellationToken);

    /// <summary>
    /// Ghi nhận yêu cầu hoàn tiền cho giao dịch thanh toán (<c>refund_requested</c>).
    /// </summary>
    Task<ClinicPaymentRefundRequestResult> RequestPaymentRefundAsync(
        Guid tenantId,
        Guid paymentId,
        string reason,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// Hoàn tất hoàn tiền trong một transaction: chuyển <c>refund_requested</c> -&gt; <c>refunded</c>,
    /// trừ <c>amount_vnd</c> khỏi <c>paid_vnd</c> (clamp &gt;= 0) và cập nhật trạng thái hóa đơn.
    /// </summary>
    Task<ClinicPaymentSettlementOperationResult> CompletePaymentRefundAsync(
        Guid tenantId,
        Guid paymentId,
        string? note,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// Tổng hợp doanh thu thu ngân phòng khám theo khoảng thời gian (<c>7d</c>, <c>30d</c>, <c>90d</c>, <c>12m</c>).
    /// </summary>
    Task<ClinicRevenueSummaryResponse> GetRevenueSummaryAsync(
        Guid tenantId,
        string range,
        CancellationToken cancellationToken);
}

/// <summary>
/// Model nội bộ tạo mới hóa đơn bệnh nhân tại phòng khám.
/// </summary>
public sealed record CreateClinicInvoiceModel(
    Guid Id,
    Guid TenantId,
    string InvoiceNumber,
    Guid? PatientId,
    string PatientName,
    Guid? AppointmentId,
    DateOnly IssuedDate,
    DateOnly? DueDate,
    long SubtotalVnd,
    long DiscountVnd,
    long TotalVnd,
    IReadOnlyList<ClinicInvoiceLineItemDto> LineItems,
    string Notes,
    DateTimeOffset NowUtc);

/// <summary>
/// Model nội bộ thu tiền cho một hóa đơn bệnh nhân.
/// </summary>
public sealed record CollectClinicPaymentModel(
    Guid PaymentId,
    Guid TenantId,
    Guid InvoiceId,
    string PaymentNumber,
    string Method,
    long AmountVnd,
    string? ReferenceCode,
    string Note,
    DateTimeOffset CollectedAtUtc);

/// <summary>
/// Kết quả thao tác thu tiền hoặc hoàn tất hoàn tiền ở Repository layer.
/// </summary>
public sealed record ClinicPaymentSettlementOperationResult(
    string Outcome,
    ClinicPaymentSettlementResponse? Settlement = null,
    string? Message = null);

/// <summary>
/// Kết quả thao tác yêu cầu hoàn tiền ở Repository layer.
/// </summary>
public sealed record ClinicPaymentRefundRequestResult(
    string Outcome,
    ClinicPaymentResponse? Payment = null,
    string? Message = null);
