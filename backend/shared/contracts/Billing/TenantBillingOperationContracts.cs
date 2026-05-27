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

/// <summary>
/// Request huy operation-intent billing provider-free truoc khi worker xu ly.
/// </summary>
/// <param name="Reason">Ly do huy operation intent de luu audit.</param>
/// <param name="RequestedBy">Actor Owner Admin yeu cau huy operation intent.</param>
public sealed record TenantBillingOperationCancelRequest(
    string Reason,
    string RequestedBy);

/// <summary>
/// Request dua operation-intent billing non-refund ve queue retry.
/// </summary>
/// <param name="Reason">Ly do retry operation intent de luu audit.</param>
/// <param name="RequestedBy">Actor Owner Admin yeu cau retry operation intent.</param>
public sealed record TenantBillingOperationRetryRequest(
    string Reason,
    string RequestedBy);

/// <summary>
/// Metadata JSON an toan cua operation-intent billing trong tenant scope.
/// </summary>
/// <param name="OperationId">Dinh danh operation intent trong Billing Service.</param>
/// <param name="TenantId">Tenant so huu operation intent.</param>
/// <param name="MetadataJson">Metadata JSON provider-free/audit da luu, khong chua secret.</param>
/// <param name="Source">Nguon read-model tra ve cho operator.</param>
public sealed record TenantBillingOperationMetadataResponse(
    Guid OperationId,
    Guid TenantId,
    string MetadataJson,
    string Source);

/// <summary>
/// Summary operation-intent billing cua mot tenant theo trang thai xu ly.
/// </summary>
/// <param name="TenantId">Tenant duoc tong hop operation intents.</param>
/// <param name="Total">Tong so operation intent cua tenant.</param>
/// <param name="Queued">So operation intent dang cho xu ly.</param>
/// <param name="Processing">So operation intent dang duoc worker/provider xu ly.</param>
/// <param name="Completed">So operation intent da hoan tat.</param>
/// <param name="Failed">So operation intent xu ly loi.</param>
/// <param name="Cancelled">So operation intent da bi huy.</param>
/// <param name="OldestQueuedAtUtc">Thoi diem queued cu nhat con cho xu ly, null neu khong co backlog.</param>
/// <param name="LatestFailedAtUtc">Thoi diem failed gan nhat, null neu chua co failure.</param>
/// <param name="LatestCompletedAtUtc">Thoi diem completed gan nhat, null neu chua co operation hoan tat.</param>
/// <param name="Source">Nguon du lieu read-model tra ve cho UI/operator.</param>
public sealed record TenantBillingOperationSummaryResponse(
    Guid TenantId,
    int Total,
    int Queued,
    int Processing,
    int Completed,
    int Failed,
    int Cancelled,
    DateTimeOffset? OldestQueuedAtUtc,
    DateTimeOffset? LatestFailedAtUtc,
    DateTimeOffset? LatestCompletedAtUtc,
    string Source);

/// <summary>
/// Row ledger refund provider-free cua mot tenant.
/// </summary>
/// <param name="RefundLedgerId">Dinh danh row ledger refund trong Billing Service.</param>
/// <param name="TenantId">Tenant so huu refund ledger.</param>
/// <param name="OperationId">Operation-intent refund tao ra row ledger nay.</param>
/// <param name="InvoiceId">Hoa don duoc yeu cau refund.</param>
/// <param name="RequestedAmount">So tien snapshot tu invoice neu read model co du lieu.</param>
/// <param name="Status">Trang thai xu ly refund ledger.</param>
/// <param name="RequestedBy">Actor Owner Admin tao refund request.</param>
/// <param name="Reason">Ly do nghiep vu cua refund request.</param>
/// <param name="ProviderReference">Ma tham chieu provider neu worker sau nay da xu ly.</param>
/// <param name="CreatedAtUtc">Thoi diem tao ledger theo UTC.</param>
/// <param name="UpdatedAtUtc">Thoi diem cap nhat ledger gan nhat theo UTC.</param>
public sealed record TenantBillingRefundLedgerResponse(
    Guid RefundLedgerId,
    Guid TenantId,
    Guid OperationId,
    Guid InvoiceId,
    decimal? RequestedAmount,
    string Status,
    string RequestedBy,
    string Reason,
    string? ProviderReference,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

/// <summary>
/// Danh sach refund ledger cua mot tenant cho Owner Admin theo doi.
/// </summary>
/// <param name="TenantId">Tenant duoc truy van refund ledger.</param>
/// <param name="Items">Cac row refund ledger moi nhat.</param>
public sealed record TenantBillingRefundLedgerListResponse(
    Guid TenantId,
    IReadOnlyCollection<TenantBillingRefundLedgerResponse> Items);

/// <summary>
/// Summary refund ledger cua mot tenant theo trang thai settlement provider-free.
/// </summary>
/// <param name="TenantId">Tenant duoc tong hop refund ledger.</param>
/// <param name="Total">Tong so row refund ledger cua tenant.</param>
/// <param name="Requested">So row moi ghi nhan va chua duoc worker claim.</param>
/// <param name="Processing">So row dang duoc worker/provider xu ly.</param>
/// <param name="Settled">So row da co provider reference va hoan tat settlement.</param>
/// <param name="Failed">So row provider/client xu ly loi.</param>
/// <param name="Cancelled">So row da bi huy neu workflow sau nay ho tro cancel ledger.</param>
/// <param name="RequestedAmountTotal">Tong requested amount co snapshot trong refund ledger.</param>
/// <param name="SettledAmountTotal">Tong requested amount cua cac row da settled.</param>
/// <param name="FailedAmountTotal">Tong requested amount cua cac row failed.</param>
/// <param name="OldestRequestedAtUtc">Thoi diem refund requested cu nhat con cho xu ly, null neu khong co backlog.</param>
/// <param name="LatestFailedAtUtc">Thoi diem failed gan nhat, null neu chua co failure.</param>
/// <param name="LatestSettledAtUtc">Thoi diem settled gan nhat, null neu chua co settlement.</param>
/// <param name="Source">Nguon du lieu read-model tra ve cho UI/operator.</param>
public sealed record TenantBillingRefundLedgerSummaryResponse(
    Guid TenantId,
    int Total,
    int Requested,
    int Processing,
    int Settled,
    int Failed,
    int Cancelled,
    decimal RequestedAmountTotal,
    decimal SettledAmountTotal,
    decimal FailedAmountTotal,
    DateTimeOffset? OldestRequestedAtUtc,
    DateTimeOffset? LatestFailedAtUtc,
    DateTimeOffset? LatestSettledAtUtc,
    string Source);

/// <summary>
/// Row outbox provider-free cho worker payment provider xu ly refund o slice sau.
/// </summary>
/// <param name="OutboxId">Dinh danh row outbox trong Billing Service.</param>
/// <param name="TenantId">Tenant so huu refund provider outbox.</param>
/// <param name="OperationId">Operation-intent refund tao ra outbox row.</param>
/// <param name="RefundLedgerId">Refund ledger row duoc outbox tham chieu.</param>
/// <param name="InvoiceId">Hoa don can refund theo read model Billing Service.</param>
/// <param name="Status">Trang thai provider-free hien tai cua outbox.</param>
/// <param name="ProviderReference">Ma tham chieu provider neu worker sau nay da xu ly.</param>
/// <param name="AttemptCount">So lan worker da thu xu ly row nay.</param>
/// <param name="NextAttemptAtUtc">Thoi diem retry tiep theo neu co.</param>
/// <param name="LastError">Loi an toan gan nhat neu worker xu ly fail.</param>
/// <param name="CreatedAtUtc">Thoi diem queue outbox theo UTC.</param>
/// <param name="UpdatedAtUtc">Thoi diem cap nhat outbox gan nhat theo UTC.</param>
public sealed record TenantBillingRefundProviderOutboxResponse(
    Guid OutboxId,
    Guid TenantId,
    Guid OperationId,
    Guid RefundLedgerId,
    Guid InvoiceId,
    string Status,
    string? ProviderReference,
    int AttemptCount,
    DateTimeOffset? NextAttemptAtUtc,
    string? LastError,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

/// <summary>
/// Danh sach refund provider outbox cua mot tenant cho Owner Admin theo doi queue payment provider.
/// </summary>
/// <param name="TenantId">Tenant duoc truy van refund provider outbox.</param>
/// <param name="Items">Cac row refund provider outbox moi nhat.</param>
public sealed record TenantBillingRefundProviderOutboxListResponse(
    Guid TenantId,
    IReadOnlyCollection<TenantBillingRefundProviderOutboxResponse> Items);

/// <summary>
/// Summary van hanh refund provider outbox cua mot tenant theo trang thai worker.
/// </summary>
/// <param name="TenantId">Tenant duoc tong hop refund provider outbox.</param>
/// <param name="Total">Tong so row refund provider outbox cua tenant.</param>
/// <param name="QueuedProviderFree">So row dang cho worker/provider claim.</param>
/// <param name="Claimed">So row dang duoc worker claim xu ly.</param>
/// <param name="Failed">So row provider/client da xu ly loi.</param>
/// <param name="Sent">So row provider da chap nhan refund.</param>
/// <param name="Cancelled">So row da bi Owner Admin huy truoc provider send.</param>
/// <param name="OldestQueuedAtUtc">Thoi diem queued cu nhat con cho xu ly, null neu khong co backlog.</param>
/// <param name="LatestFailedAtUtc">Thoi diem failed gan nhat, null neu chua co failure.</param>
/// <param name="Source">Nguon du lieu read-model tra ve cho UI/operator.</param>
public sealed record TenantBillingRefundProviderOutboxSummaryResponse(
    Guid TenantId,
    int Total,
    int QueuedProviderFree,
    int Claimed,
    int Failed,
    int Sent,
    int Cancelled,
    DateTimeOffset? OldestQueuedAtUtc,
    DateTimeOffset? LatestFailedAtUtc,
    string Source);

/// <summary>
/// Chi tiet outbox refund provider-free, gom payload JSON an toan de Owner Admin doi chieu worker sau nay.
/// </summary>
/// <param name="OutboxId">Dinh danh row outbox trong Billing Service.</param>
/// <param name="TenantId">Tenant so huu refund provider outbox.</param>
/// <param name="OperationId">Operation-intent refund tao ra outbox row.</param>
/// <param name="RefundLedgerId">Refund ledger row duoc outbox tham chieu.</param>
/// <param name="InvoiceId">Hoa don can refund theo read model Billing Service.</param>
/// <param name="Status">Trang thai provider-free hien tai cua outbox.</param>
/// <param name="ProviderReference">Ma tham chieu provider neu worker sau nay da xu ly.</param>
/// <param name="AttemptCount">So lan worker da thu xu ly row nay.</param>
/// <param name="NextAttemptAtUtc">Thoi diem retry tiep theo neu co.</param>
/// <param name="LastError">Loi an toan gan nhat neu worker xu ly fail.</param>
/// <param name="ProviderPayloadJson">Payload JSON an toan duoc queue cho worker, khong chua secret provider.</param>
/// <param name="CreatedAtUtc">Thoi diem queue outbox theo UTC.</param>
/// <param name="UpdatedAtUtc">Thoi diem cap nhat outbox gan nhat theo UTC.</param>
public sealed record TenantBillingRefundProviderOutboxDetailResponse(
    Guid OutboxId,
    Guid TenantId,
    Guid OperationId,
    Guid RefundLedgerId,
    Guid InvoiceId,
    string Status,
    string? ProviderReference,
    int AttemptCount,
    DateTimeOffset? NextAttemptAtUtc,
    string? LastError,
    string ProviderPayloadJson,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

/// <summary>
/// Request provider-free de Owner Admin dua refund provider outbox loi ve queue retry.
/// </summary>
/// <param name="Reason">Ly do nghiep vu khi requeue refund provider outbox.</param>
/// <param name="RequestedBy">Actor Owner Admin yeu cau retry.</param>
public sealed record TenantBillingRefundProviderOutboxRetryRequest(
    string Reason,
    string RequestedBy);

/// <summary>
/// Request provider-free de Owner Admin huy mot refund provider outbox chua gui sang payment provider.
/// </summary>
/// <param name="Reason">Ly do nghiep vu khi huy refund provider outbox.</param>
/// <param name="RequestedBy">Actor Owner Admin yeu cau huy queue.</param>
public sealed record TenantBillingRefundProviderOutboxCancelRequest(
    string Reason,
    string RequestedBy);
