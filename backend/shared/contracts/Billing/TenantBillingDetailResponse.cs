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
/// Dong lich su thay doi goi cua tenant trong read model billing.
/// </summary>
/// <param name="ChangedAt">Thoi diem thay doi goi.</param>
/// <param name="FromPlanCode">Ma goi truoc do, null neu la lan gan dau.</param>
/// <param name="ToPlanCode">Ma goi sau khi thay doi.</param>
/// <param name="Reason">Ly do nghiep vu hoac nguon thao tac thay doi goi.</param>
public sealed record TenantBillingPlanChangeResponse(
    DateTimeOffset ChangedAt,
    string? FromPlanCode,
    string ToPlanCode,
    string Reason);

/// <summary>
/// Dong usage read-only cua tenant de Owner Admin doi chieu voi goi billing.
/// </summary>
/// <param name="Metric">Ten chi so su dung.</param>
/// <param name="Used">Gia tri da su dung.</param>
/// <param name="Limit">Gioi han cua goi neu co.</param>
/// <param name="Unit">Don vi hien thi cua chi so.</param>
public sealed record TenantBillingUsageResponse(
    string Metric,
    decimal Used,
    decimal? Limit,
    string Unit);
