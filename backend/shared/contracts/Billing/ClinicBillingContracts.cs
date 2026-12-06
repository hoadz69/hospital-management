namespace ClinicSaaS.Contracts.Billing;

/// <summary>
/// Mã trạng thái chuẩn hóa của hóa đơn bệnh nhân tại phòng khám.
/// </summary>
public static class ClinicInvoiceStatusCodes
{
    /// <summary>
    /// Hóa đơn chờ thanh toán.
    /// </summary>
    public const string Pending = "pending";

    /// <summary>
    /// Hóa đơn đã thanh toán đủ.
    /// </summary>
    public const string Paid = "paid";

    /// <summary>
    /// Hóa đơn đã thanh toán một phần.
    /// </summary>
    public const string PartiallyPaid = "partially_paid";

    /// <summary>
    /// Hóa đơn quá hạn thanh toán.
    /// </summary>
    public const string Overdue = "overdue";

    /// <summary>
    /// Hóa đơn đã được hoàn tiền toàn phần.
    /// </summary>
    public const string Refunded = "refunded";

    /// <summary>
    /// Hóa đơn đã hủy bỏ.
    /// </summary>
    public const string Void = "void";

    /// <summary>
    /// Danh sách đầy đủ các trạng thái hợp lệ của hóa đơn bệnh nhân.
    /// </summary>
    public static readonly string[] All =
    [
        Pending,
        Paid,
        PartiallyPaid,
        Overdue,
        Refunded,
        Void
    ];
}

/// <summary>
/// Phương thức thanh toán hợp lệ tại quầy thu ngân phòng khám.
/// </summary>
public static class ClinicPaymentMethodCodes
{
    public const string Cash = "Cash";
    public const string VietQR = "VietQR";
    public const string VNPay = "VNPay";
    public const string MoMo = "MoMo";
    public const string Card = "Card";
    public const string Insurance = "Insurance";

    /// <summary>
    /// Danh sách đầy đủ các phương thức thanh toán hợp lệ.
    /// </summary>
    public static readonly string[] All =
    [
        Cash,
        VietQR,
        VNPay,
        MoMo,
        Card,
        Insurance
    ];
}

/// <summary>
/// Trạng thái xử lý giao dịch thanh toán của bệnh nhân tại phòng khám.
/// </summary>
public static class ClinicPaymentStatusCodes
{
    /// <summary>
    /// Giao dịch đã khớp và được tính vào tổng tiền đã thanh toán của hóa đơn.
    /// </summary>
    public const string Matched = "matched";

    /// <summary>
    /// Giao dịch đang chờ đối soát thêm.
    /// </summary>
    public const string Pending = "pending";

    /// <summary>
    /// Giao dịch đã phát sinh yêu cầu hoàn tiền và đang chờ hoàn tất.
    /// </summary>
    public const string RefundRequested = "refund_requested";

    /// <summary>
    /// Giao dịch đã hoàn tiền thành công.
    /// </summary>
    public const string Refunded = "refunded";

    /// <summary>
    /// Danh sách đầy đủ các trạng thái hợp lệ của giao dịch thanh toán.
    /// </summary>
    public static readonly string[] All =
    [
        Matched,
        Pending,
        RefundRequested,
        Refunded
    ];
}

/// <summary>
/// Khoảng thời gian hỗ trợ thống kê biểu đồ doanh thu phòng khám.
/// </summary>
public static class ClinicRevenueRangeCodes
{
    public const string Range7d = "7d";
    public const string Range30d = "30d";
    public const string Range90d = "90d";
    public const string Range12m = "12m";

    /// <summary>
    /// Danh sách các khoảng thời gian hợp lệ cho báo cáo doanh thu thu ngân.
    /// </summary>
    public static readonly string[] All =
    [
        Range7d,
        Range30d,
        Range90d,
        Range12m
    ];
}

/// <summary>
/// Một dòng dịch vụ/chi phí chi tiết trong hóa đơn bệnh nhân tại phòng khám.
/// </summary>
/// <param name="Description">Tên dịch vụ hoặc hạng mục thu phí.</param>
/// <param name="Quantity">Số lượng thực hiện.</param>
/// <param name="UnitPriceVnd">Đơn giá tính bằng VND.</param>
/// <param name="LineTotalVnd">Thành tiền của dòng tính bằng VND.</param>
/// <param name="ServiceId">Định danh dịch vụ trong Catalog Service nếu có.</param>
public sealed record ClinicInvoiceLineItemDto(
    string Description,
    int Quantity,
    long UnitPriceVnd,
    long LineTotalVnd,
    Guid? ServiceId = null);

/// <summary>
/// Response thông tin hóa đơn bệnh nhân thuộc phạm vi một tenant phòng khám.
/// </summary>
/// <param name="Id">Định danh hóa đơn.</param>
/// <param name="TenantId">Tenant sở hữu hóa đơn.</param>
/// <param name="InvoiceNumber">Số hóa đơn duy nhất trong tenant, ví dụ INV-2026-0584.</param>
/// <param name="PatientId">Định danh bệnh nhân nếu gắn hồ sơ bệnh nhân.</param>
/// <param name="PatientName">Tên bệnh nhân hiển thị trên hóa đơn.</param>
/// <param name="AppointmentId">Định danh lịch hẹn liên quan nếu có.</param>
/// <param name="IssuedDate">Ngày phát hành hóa đơn.</param>
/// <param name="DueDate">Ngày đến hạn thanh toán nếu có.</param>
/// <param name="SubtotalVnd">Tổng tiền trước chiết khấu tính bằng VND.</param>
/// <param name="DiscountVnd">Số tiền giảm giá/chiết khấu tính bằng VND.</param>
/// <param name="TotalVnd">Tổng tiền phải thanh toán sau chiết khấu tính bằng VND.</param>
/// <param name="PaidVnd">Tổng số tiền đã thu thực tế tính bằng VND.</param>
/// <param name="Status">Trạng thái hóa đơn: pending, paid, partially_paid, overdue, refunded hoặc void.</param>
/// <param name="LineItems">Danh sách chi tiết các dòng thu phí của hóa đơn.</param>
/// <param name="Notes">Ghi chú kèm theo hóa đơn.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo hóa đơn theo UTC.</param>
/// <param name="UpdatedAtUtc">Thời điểm cập nhật hóa đơn gần nhất theo UTC.</param>
/// <param name="Source">Nguồn dữ liệu trả về, ví dụ postgresql-live.</param>
public sealed record ClinicInvoiceResponse(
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
    long PaidVnd,
    string Status,
    IReadOnlyList<ClinicInvoiceLineItemDto> LineItems,
    string Notes,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    string Source);

/// <summary>
/// Response danh sách hóa đơn bệnh nhân của phòng khám.
/// </summary>
/// <param name="Items">Danh sách hóa đơn khớp điều kiện lọc.</param>
/// <param name="Total">Tổng số hóa đơn trả về.</param>
/// <param name="Source">Nguồn dữ liệu trả về, ví dụ postgresql-live.</param>
public sealed record ClinicInvoiceListResponse(
    IReadOnlyList<ClinicInvoiceResponse> Items,
    int Total,
    string Source);

/// <summary>
/// Request tạo hóa đơn bệnh nhân mới tại quầy thu ngân phòng khám.
/// </summary>
/// <param name="PatientId">Định danh bệnh nhân nếu chọn từ danh bạ bệnh nhân.</param>
/// <param name="PatientName">Tên bệnh nhân hiển thị trên hóa đơn.</param>
/// <param name="AppointmentId">Định danh lịch hẹn liên quan nếu có.</param>
/// <param name="IssuedDate">Ngày phát hành hóa đơn; mặc định ngày UTC hiện tại nếu null.</param>
/// <param name="DueDate">Ngày đến hạn thanh toán nếu có.</param>
/// <param name="DiscountVnd">Số tiền giảm giá tính bằng VND.</param>
/// <param name="LineItems">Danh sách các dòng dịch vụ cần lập hóa đơn.</param>
/// <param name="Notes">Ghi chú thêm cho hóa đơn nếu có.</param>
/// <param name="InvoiceNumber">Số hóa đơn tùy chỉnh; nếu bỏ trống service tự sinh số tuần tự.</param>
public sealed record CreateClinicInvoiceRequest(
    Guid? PatientId,
    string PatientName,
    Guid? AppointmentId,
    DateOnly? IssuedDate,
    DateOnly? DueDate,
    long DiscountVnd,
    IReadOnlyList<ClinicInvoiceLineItemDto> LineItems,
    string? Notes,
    string? InvoiceNumber);

/// <summary>
/// Response thông tin một giao dịch thanh toán của bệnh nhân tại phòng khám.
/// </summary>
/// <param name="Id">Định danh giao dịch thanh toán.</param>
/// <param name="TenantId">Tenant sở hữu giao dịch.</param>
/// <param name="PaymentNumber">Số phiếu thu duy nhất trong tenant, ví dụ PAY-2026-019.</param>
/// <param name="InvoiceId">Định danh hóa đơn được thanh toán.</param>
/// <param name="InvoiceNumber">Số hóa đơn tương ứng nếu có.</param>
/// <param name="PatientName">Tên bệnh nhân thực hiện thanh toán.</param>
/// <param name="Method">Phương thức thanh toán: Cash, VietQR, VNPay, MoMo, Card hoặc Insurance.</param>
/// <param name="AmountVnd">Số tiền giao dịch tính bằng VND.</param>
/// <param name="Status">Trạng thái giao dịch: matched, pending, refund_requested hoặc refunded.</param>
/// <param name="CollectedAtUtc">Thời điểm thu tiền theo UTC.</param>
/// <param name="ReferenceCode">Mã tham chiếu giao dịch bên thứ ba nếu có.</param>
/// <param name="Note">Ghi chú thu ngân hoặc đối soát.</param>
/// <param name="RefundReason">Lý do yêu cầu hoàn tiền nếu giao dịch có yêu cầu hoàn.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo bản ghi theo UTC.</param>
/// <param name="UpdatedAtUtc">Thời điểm cập nhật bản ghi gần nhất theo UTC.</param>
/// <param name="Source">Nguồn dữ liệu trả về, ví dụ postgresql-live.</param>
public sealed record ClinicPaymentResponse(
    Guid Id,
    Guid TenantId,
    string PaymentNumber,
    Guid InvoiceId,
    string? InvoiceNumber,
    string PatientName,
    string Method,
    long AmountVnd,
    string Status,
    DateTimeOffset CollectedAtUtc,
    string? ReferenceCode,
    string Note,
    string? RefundReason,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    string Source);

/// <summary>
/// Response danh sách giao dịch thanh toán của phòng khám.
/// </summary>
/// <param name="Items">Danh sách giao dịch khớp bộ lọc.</param>
/// <param name="Total">Tổng số giao dịch trả về.</param>
/// <param name="Source">Nguồn dữ liệu trả về, ví dụ postgresql-live.</param>
public sealed record ClinicPaymentListResponse(
    IReadOnlyList<ClinicPaymentResponse> Items,
    int Total,
    string Source);

/// <summary>
/// Request thu tiền cho một hóa đơn bệnh nhân.
/// </summary>
/// <param name="Method">Phương thức thanh toán: Cash, VietQR, VNPay, MoMo, Card hoặc Insurance.</param>
/// <param name="AmountVnd">Số tiền thu được tính bằng VND, phải lớn hơn 0.</param>
/// <param name="ReferenceCode">Mã tham chiếu giao dịch nếu thanh toán qua chuyển khoản/ví/thẻ.</param>
/// <param name="Note">Ghi chú thu tiền của thu ngân.</param>
/// <param name="PaymentNumber">Số phiếu thu tùy chọn; nếu bỏ trống service tự sinh.</param>
public sealed record CollectClinicPaymentRequest(
    string Method,
    long AmountVnd,
    string? ReferenceCode,
    string? Note,
    string? PaymentNumber);

/// <summary>
/// Request ghi nhận yêu cầu hoàn tiền cho một giao dịch thanh toán.
/// </summary>
/// <param name="Reason">Lý do hoàn tiền bắt buộc để phục vụ đối soát và audit.</param>
/// <param name="RequestedBy">Tên hoặc mã người yêu cầu hoàn tiền nếu có.</param>
public sealed record RequestClinicPaymentRefundRequest(
    string Reason,
    string? RequestedBy);

/// <summary>
/// Request xác nhận hoàn tất hoàn tiền cho giao dịch đang ở trạng thái <c>refund_requested</c>.
/// </summary>
/// <param name="Note">Ghi chú đối soát bổ sung khi hoàn tất hoàn tiền.</param>
/// <param name="CompletedBy">Người thực hiện xác nhận hoàn tất hoàn tiền.</param>
/// <param name="AuditReason">Lý do audit bổ sung nếu có.</param>
public sealed record CompleteClinicPaymentRefundRequest(
    string? Note,
    string? CompletedBy,
    string? AuditReason);

/// <summary>
/// Response sau khi thu tiền hoặc hoàn tất hoàn tiền, trả kèm số tiền đã thu (<c>paid_vnd</c>) và trạng thái mới của hóa đơn.
/// </summary>
/// <param name="Payment">Thông tin giao dịch thanh toán sau cập nhật.</param>
/// <param name="InvoiceId">Định danh hóa đơn liên quan.</param>
/// <param name="PaidVnd">Tổng tiền đã thanh toán mới (<c>paid_vnd</c>) được tính lại trong transaction.</param>
/// <param name="TotalVnd">Tổng tiền phải thanh toán của hóa đơn.</param>
/// <param name="InvoiceStatus">Trạng thái mới của hóa đơn sau khi tính lại <c>paid_vnd</c>.</param>
/// <param name="Source">Nguồn dữ liệu trả về, ví dụ postgresql-live.</param>
public sealed record ClinicPaymentSettlementResponse(
    ClinicPaymentResponse Payment,
    Guid InvoiceId,
    long PaidVnd,
    long TotalVnd,
    string InvoiceStatus,
    string Source);

/// <summary>
/// Một cột dữ liệu doanh thu theo bucket thời gian phục vụ vẽ biểu đồ trên màn Billing.
/// </summary>
/// <param name="BucketKey">Khóa định danh bucket thời gian, ví dụ ngày ISO hoặc tháng.</param>
/// <param name="Label">Nhãn ngắn gọn hiển thị dưới trục hoành biểu đồ.</param>
/// <param name="RevenueVnd">Tổng doanh thu thực thu trong bucket tính bằng VND.</param>
/// <param name="InvoiceCount">Số lượng hóa đơn phát sinh trong bucket.</param>
/// <param name="PaymentCount">Số lượng giao dịch thanh toán hợp lệ trong bucket.</param>
public sealed record ClinicRevenueBarDto(
    string BucketKey,
    string Label,
    long RevenueVnd,
    int InvoiceCount,
    int PaymentCount);

/// <summary>
/// Response tổng hợp doanh thu thu ngân phòng khám theo khoảng thời gian (<c>7d</c>, <c>30d</c>, <c>90d</c>, <c>12m</c>).
/// </summary>
/// <param name="TenantId">Tenant sở hữu dữ liệu doanh thu.</param>
/// <param name="Range">Khoảng thời gian đã chọn: 7d, 30d, 90d hoặc 12m.</param>
/// <param name="TotalRevenueVnd">Tổng giá trị hóa đơn hợp lệ trong khoảng thời gian tính bằng VND.</param>
/// <param name="CollectedVnd">Tổng số tiền đã thu thực tế (không tính giao dịch đã hoàn) tính bằng VND.</param>
/// <param name="OutstandingVnd">Tổng số tiền còn phải thu của các hóa đơn chưa tất toán tính bằng VND.</param>
/// <param name="RefundedVnd">Tổng số tiền đã hoàn trả cho bệnh nhân trong khoảng thời gian tính bằng VND.</param>
/// <param name="InvoiceCount">Tổng số hóa đơn trong khoảng thời gian.</param>
/// <param name="PaidInvoiceCount">Số lượng hóa đơn đã thanh toán đủ.</param>
/// <param name="Bars">Danh sách các cột dữ liệu doanh thu theo từng bucket thời gian.</param>
/// <param name="Source">Nguồn dữ liệu trả về, ví dụ postgresql-live.</param>
public sealed record ClinicRevenueSummaryResponse(
    Guid TenantId,
    string Range,
    long TotalRevenueVnd,
    long CollectedVnd,
    long OutstandingVnd,
    long RefundedVnd,
    int InvoiceCount,
    int PaidInvoiceCount,
    IReadOnlyList<ClinicRevenueBarDto> Bars,
    string Source);
