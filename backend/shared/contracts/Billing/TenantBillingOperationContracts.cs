namespace ClinicSaaS.Contracts.Billing;

/// <summary>
/// Request tao operation-intent billing tu Owner Admin.
/// </summary>
/// <param name="InvoiceId">Hoa don lien quan neu operation can invoice cu the.</param>
/// <param name="TargetPlanCode">Ma goi dich den neu operation la doi goi.</param>
/// <param name="Reason">Ly do thao tac billing do Owner Admin cung cap.</param>
/// <param name="RequestedBy">Nguoi hoac tai khoan Owner Admin yeu cau thao tac.</param>
public sealed record TenantBillingOperationRequest(
    Guid? InvoiceId,
    string? TargetPlanCode,
    string Reason,
    string RequestedBy);

/// <summary>
/// Response sau khi Billing Service ghi nhan operation-intent.
/// </summary>
/// <param name="OperationId">Dinh danh operation intent trong Billing Service.</param>
/// <param name="TenantId">Tenant so huu operation intent.</param>
/// <param name="OperationType">Loai operation: export, reminder, refund, plan-change, suspension-review.</param>
/// <param name="Status">Trang thai hien tai cua operation intent.</param>
/// <param name="InvoiceId">Hoa don lien quan neu co.</param>
/// <param name="TargetPlanCode">Ma goi dich den neu co.</param>
/// <param name="RequestedBy">Actor Owner Admin da tao operation intent.</param>
/// <param name="Reason">Ly do nghiep vu cua operation intent.</param>
/// <param name="CreatedAtUtc">Thoi diem tao operation intent theo UTC.</param>
public sealed record TenantBillingOperationResponse(
    Guid OperationId,
    Guid TenantId,
    string OperationType,
    string Status,
    Guid? InvoiceId,
    string? TargetPlanCode,
    string RequestedBy,
    string Reason,
    DateTimeOffset CreatedAtUtc);

/// <summary>
/// Danh sach operation-intent billing cua mot tenant.
/// </summary>
/// <param name="TenantId">Tenant duoc truy van operation intents.</param>
/// <param name="Items">Cac operation intent da ghi nhan cho tenant.</param>
public sealed record TenantBillingOperationListResponse(
    Guid TenantId,
    IReadOnlyCollection<TenantBillingOperationResponse> Items);
