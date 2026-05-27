namespace ClinicSaaS.Contracts.Billing;

/// <summary>
/// Response read-only cho Owner Admin xem snapshot billing cua mot tenant.
/// </summary>
/// <param name="TenantId">Tenant duoc Owner Admin truy van billing.</param>
/// <param name="PlanCode">Ma goi dang hieu luc cua tenant.</param>
/// <param name="PlanName">Ten hien thi cua goi dang hieu luc.</param>
/// <param name="Mrr">Doanh thu dinh ky hang thang du kien cua tenant.</param>
/// <param name="Outstanding">Tong tien chua thanh toan cua tenant.</param>
/// <param name="NextInvoiceDate">Ngay du kien phat hanh hoa don tiep theo.</param>
/// <param name="Invoices">Danh sach hoa don gan nhat trong read model.</param>
/// <param name="Payments">Danh sach thanh toan gan nhat trong read model.</param>
/// <param name="PlanChanges">Lich su thay doi goi gan nhat trong read model.</param>
/// <param name="Usage">Snapshot su dung module/tai nguyen cua tenant.</param>
/// <param name="Source">Nguon du lieu cua response, vi du `contract-stub` khi chua co persistence billing.</param>
public sealed record TenantBillingDetailResponse(
    Guid TenantId,
    string PlanCode,
    string PlanName,
    decimal Mrr,
    decimal Outstanding,
    DateOnly NextInvoiceDate,
    IReadOnlyCollection<TenantBillingInvoiceResponse> Invoices,
    IReadOnlyCollection<TenantBillingPaymentResponse> Payments,
    IReadOnlyCollection<TenantBillingPlanChangeResponse> PlanChanges,
    IReadOnlyCollection<TenantBillingUsageResponse> Usage,
    string Source);

/// <summary>
/// Dong hoa don read-only hien thi trong billing snapshot cua tenant.
/// </summary>
/// <param name="InvoiceId">Dinh danh hoa don trong read model.</param>
/// <param name="InvoiceNumber">So hoa don hien thi cho Owner Admin.</param>
/// <param name="IssuedDate">Ngay phat hanh hoa don.</param>
/// <param name="DueDate">Ngay den han thanh toan.</param>
/// <param name="Amount">Tong tien tren hoa don.</param>
/// <param name="Status">Trang thai hoa don da chuan hoa cho UI.</param>
public sealed record TenantBillingInvoiceResponse(
    Guid InvoiceId,
    string InvoiceNumber,
    DateOnly IssuedDate,
    DateOnly DueDate,
    decimal Amount,
    string Status);

/// <summary>
/// Chi tiết hóa đơn read-only để Owner Admin đối chiếu từ billing read model.
/// </summary>
/// <param name="InvoiceId">Dinh danh hóa đơn trong Billing Service.</param>
/// <param name="TenantId">Tenant sở hữu hóa đơn.</param>
/// <param name="InvoiceNumber">Số hóa đơn hiển thị cho Owner Admin.</param>
/// <param name="IssuedDate">Ngày phát hành hóa đơn.</param>
/// <param name="DueDate">Ngày đến hạn thanh toán.</param>
/// <param name="Amount">Tổng tiền trên hóa đơn.</param>
/// <param name="Status">Trạng thái hóa đơn đã chuẩn hóa cho UI.</param>
/// <param name="Source">Nguồn read-model trả về cho operator.</param>
public sealed record TenantBillingInvoiceDetailResponse(
    Guid InvoiceId,
    Guid TenantId,
    string InvoiceNumber,
    DateOnly IssuedDate,
    DateOnly DueDate,
    decimal Amount,
    string Status,
    string Source);

/// <summary>
/// Dong thanh toan read-only gan voi tenant billing snapshot.
/// </summary>
/// <param name="PaymentId">Dinh danh thanh toan trong read model.</param>
/// <param name="PaidAt">Thoi diem ghi nhan thanh toan.</param>
/// <param name="Amount">So tien da thanh toan.</param>
/// <param name="Method">Kenh/phuong thuc thanh toan.</param>
/// <param name="Status">Trang thai thanh toan da chuan hoa cho UI.</param>
public sealed record TenantBillingPaymentResponse(
    Guid PaymentId,
    DateTimeOffset PaidAt,
    decimal Amount,
    string Method,
    string Status);

/// <summary>
/// Chi tiết thanh toán read-only dùng như receipt provider-free cho Owner Admin.
/// </summary>
/// <param name="PaymentId">Dinh danh thanh toán trong Billing Service.</param>
/// <param name="TenantId">Tenant sở hữu thanh toán.</param>
/// <param name="PaidAt">Thời điểm ghi nhận thanh toán.</param>
/// <param name="Amount">Số tiền đã thanh toán.</param>
/// <param name="Method">Kênh/phương thức thanh toán.</param>
/// <param name="Status">Trạng thái thanh toán đã chuẩn hóa cho UI.</param>
/// <param name="ReceiptReference">Mã receipt an toàn để operator đối chiếu, không chứa secret provider.</param>
/// <param name="Source">Nguồn read-model trả về cho operator.</param>
public sealed record TenantBillingPaymentDetailResponse(
    Guid PaymentId,
    Guid TenantId,
    DateTimeOffset PaidAt,
    decimal Amount,
    string Method,
    string Status,
    string ReceiptReference,
    string Source);

/// <summary>
/// Dong lich su thay doi goi cua tenant trong read model billing.
/// </summary>
/// <param name="PlanChangeId">Dinh danh row thay doi goi trong Billing Service.</param>
/// <param name="ChangedAt">Thoi diem thay doi goi.</param>
/// <param name="FromPlanCode">Ma goi truoc do, null neu la lan gan dau.</param>
/// <param name="ToPlanCode">Ma goi sau khi thay doi.</param>
/// <param name="Reason">Ly do nghiep vu hoac nguon thao tac thay doi goi.</param>
public sealed record TenantBillingPlanChangeResponse(
    Guid PlanChangeId,
    DateTimeOffset ChangedAt,
    string? FromPlanCode,
    string ToPlanCode,
    string Reason);

/// <summary>
/// Chi tiết lịch sử đổi gói read-only để Owner Admin đối chiếu từ billing read model.
/// </summary>
/// <param name="PlanChangeId">Dinh danh row thay đổi gói trong Billing Service.</param>
/// <param name="TenantId">Tenant sở hữu lịch sử đổi gói.</param>
/// <param name="ChangedAt">Thời điểm đổi gói theo UTC.</param>
/// <param name="FromPlanCode">Mã gói trước đó, null nếu là lần đầu.</param>
/// <param name="ToPlanCode">Mã gói sau khi đổi.</param>
/// <param name="Reason">Lý do nghiệp vụ hoặc nguồn thao tác đổi gói.</param>
/// <param name="Source">Nguồn read-model trả về cho operator.</param>
public sealed record TenantBillingPlanChangeDetailResponse(
    Guid PlanChangeId,
    Guid TenantId,
    DateTimeOffset ChangedAt,
    string? FromPlanCode,
    string ToPlanCode,
    string Reason,
    string Source);

/// <summary>
/// Dong usage read-only cua tenant de Owner Admin doi chieu voi goi billing.
/// </summary>
/// <param name="UsageId">Dinh danh row usage trong Billing Service.</param>
/// <param name="Metric">Ten chi so su dung.</param>
/// <param name="Used">Gia tri da su dung.</param>
/// <param name="Limit">Gioi han cua goi neu co.</param>
/// <param name="Unit">Don vi hien thi cua chi so.</param>
public sealed record TenantBillingUsageResponse(
    Guid UsageId,
    string Metric,
    decimal Used,
    decimal? Limit,
    string Unit);

/// <summary>
/// Chi tiết usage read-only để Owner Admin đối chiếu usage với giới hạn gói.
/// </summary>
/// <param name="UsageId">Dinh danh row usage trong Billing Service.</param>
/// <param name="TenantId">Tenant sở hữu usage snapshot.</param>
/// <param name="Metric">Tên chỉ số usage.</param>
/// <param name="Used">Giá trị đã sử dụng.</param>
/// <param name="Limit">Giới hạn của gói, null nếu không giới hạn.</param>
/// <param name="Unit">Đơn vị hiển thị của chỉ số.</param>
/// <param name="Source">Nguồn read-model trả về cho operator.</param>
public sealed record TenantBillingUsageDetailResponse(
    Guid UsageId,
    Guid TenantId,
    string Metric,
    decimal Used,
    decimal? Limit,
    string Unit,
    string Source);
