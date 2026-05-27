using ClinicSaaS.Contracts.Billing;

namespace BillingService.Application.Billing;

/// <summary>
/// Port persistence cho operation-intent billing cua Owner Admin.
/// </summary>
public interface ITenantBillingOperationRequestRepository
{
    /// <summary>
    /// Ghi operation-intent moi vao read/write model Billing Service.
    /// </summary>
    /// <param name="operation">Payload operation da duoc Application validate.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Operation vua duoc persist.</returns>
    Task<TenantBillingOperationResponse> CreateAsync(
        TenantBillingOperationCreateModel operation,
        CancellationToken cancellationToken);

    /// <summary>
    /// Doc cac operation-intent cua mot tenant theo filter da duoc Application validate.
    /// </summary>
    /// <param name="tenantId">Tenant can doc operation intents.</param>
    /// <param name="limit">So dong toi da can tra ve sau khi Application clamp.</param>
    /// <param name="status">Trang thai operation can loc, null neu doc moi trang thai.</param>
    /// <param name="operationType">Loai operation can loc, null neu doc moi loai.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Danh sach operation cua tenant.</returns>
    Task<IReadOnlyCollection<TenantBillingOperationResponse>> ListAsync(
        Guid tenantId,
        int limit,
        string? status,
        string? operationType,
        CancellationToken cancellationToken);

    /// <summary>
    /// Doc mot operation-intent billing trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant so huu operation intent can doc.</param>
    /// <param name="operationId">Dinh danh operation intent can doc.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Operation intent neu ton tai trong tenant scope.</returns>
    Task<TenantBillingOperationResponse?> GetAsync(
        Guid tenantId,
        Guid operationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Doc metadata JSON cua mot operation-intent trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant so huu operation intent can doc metadata.</param>
    /// <param name="operationId">Dinh danh operation intent can doc metadata.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Metadata operation intent neu ton tai trong tenant scope.</returns>
    Task<TenantBillingOperationMetadataResponse?> GetMetadataAsync(
        Guid tenantId,
        Guid operationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Huy mot operation-intent non-refund queued/failed trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant so huu operation intent can huy.</param>
    /// <param name="operationId">Dinh danh operation intent can huy.</param>
    /// <param name="requestedBy">Actor Owner Admin yeu cau huy de luu vao metadata audit.</param>
    /// <param name="reason">Ly do huy de luu vao metadata audit.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Operation intent sau khi huy neu update thanh cong.</returns>
    Task<TenantBillingOperationResponse?> CancelOperationAsync(
        Guid tenantId,
        Guid operationId,
        string requestedBy,
        string reason,
        CancellationToken cancellationToken);

    /// <summary>
    /// Dua mot operation-intent non-refund failed/cancelled ve queue trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant so huu operation intent can retry.</param>
    /// <param name="operationId">Dinh danh operation intent can retry.</param>
    /// <param name="requestedBy">Actor Owner Admin yeu cau retry de luu vao metadata audit.</param>
    /// <param name="reason">Ly do retry de luu vao metadata audit.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Operation intent sau khi dua ve queued neu update thanh cong.</returns>
    Task<TenantBillingOperationResponse?> RetryOperationAsync(
        Guid tenantId,
        Guid operationId,
        string requestedBy,
        string reason,
        CancellationToken cancellationToken);

    /// <summary>
    /// Tong hop operation-intent billing cua mot tenant theo status.
    /// </summary>
    /// <param name="tenantId">Tenant can tong hop operation intents.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Summary operation intents theo tenant va status.</returns>
    Task<TenantBillingOperationSummaryResponse> GetSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Doc refund ledger provider-free cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant can doc refund ledger.</param>
    /// <param name="limit">So dong toi da can tra ve sau khi Application clamp.</param>
    /// <param name="status">Trang thai refund ledger can loc, null neu doc moi trang thai.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Danh sach refund ledger moi nhat cua tenant.</returns>
    Task<IReadOnlyCollection<TenantBillingRefundLedgerResponse>> ListRefundLedgerAsync(
        Guid tenantId,
        int limit,
        string? status,
        CancellationToken cancellationToken);

    /// <summary>
    /// Tong hop refund ledger cua mot tenant theo status de Owner Admin nhin settlement backlog.
    /// </summary>
    /// <param name="tenantId">Tenant can tong hop refund ledger.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Summary refund ledger theo tenant va status.</returns>
    Task<TenantBillingRefundLedgerSummaryResponse> GetRefundLedgerSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Doc mot refund ledger provider-free trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant so huu refund ledger can doc.</param>
    /// <param name="refundLedgerId">Dinh danh row refund ledger can doc.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Refund ledger neu ton tai trong tenant scope.</returns>
    Task<TenantBillingRefundLedgerResponse?> GetRefundLedgerAsync(
        Guid tenantId,
        Guid refundLedgerId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Doc refund provider outbox provider-free cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant can doc refund provider outbox.</param>
    /// <param name="limit">So dong toi da can tra ve sau khi Application clamp.</param>
    /// <param name="status">Trang thai refund provider outbox da duoc Application validate, hoac null de doc tat ca.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Danh sach refund provider outbox moi nhat cua tenant.</returns>
    Task<IReadOnlyCollection<TenantBillingRefundProviderOutboxResponse>> ListRefundProviderOutboxAsync(
        Guid tenantId,
        int limit,
        string? status,
        CancellationToken cancellationToken);

    /// <summary>
    /// Tong hop refund provider outbox cua mot tenant theo status de Owner Admin nhin backlog worker.
    /// </summary>
    /// <param name="tenantId">Tenant can tong hop refund provider outbox.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Summary queue theo tenant va status.</returns>
    Task<TenantBillingRefundProviderOutboxSummaryResponse> GetRefundProviderOutboxSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Doc chi tiet mot refund provider outbox trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant so huu outbox can doc.</param>
    /// <param name="outboxId">Dinh danh outbox can doc.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Chi tiet outbox neu ton tai trong tenant scope.</returns>
    Task<TenantBillingRefundProviderOutboxDetailResponse?> GetRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Dua mot refund provider outbox failed/cancelled ve queued-provider-free trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant so huu outbox can retry.</param>
    /// <param name="outboxId">Dinh danh outbox can retry.</param>
    /// <param name="requestedBy">Actor Owner Admin yeu cau retry de luu vao payload audit provider-free.</param>
    /// <param name="reason">Ly do retry de luu vao payload audit provider-free.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Chi tiet outbox sau khi retry neu update thanh cong.</returns>
    Task<TenantBillingRefundProviderOutboxDetailResponse?> RetryRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        string requestedBy,
        string reason,
        CancellationToken cancellationToken);

    /// <summary>
    /// Huy mot refund provider outbox queued/failed trong tenant scope truoc khi worker provider xu ly.
    /// </summary>
    /// <param name="tenantId">Tenant so huu outbox can huy.</param>
    /// <param name="outboxId">Dinh danh outbox can huy.</param>
    /// <param name="requestedBy">Actor Owner Admin yeu cau huy de luu vao payload audit provider-free.</param>
    /// <param name="reason">Ly do huy de luu vao payload audit provider-free.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Chi tiet outbox sau khi huy neu update thanh cong.</returns>
    Task<TenantBillingRefundProviderOutboxDetailResponse?> CancelRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        string requestedBy,
        string reason,
        CancellationToken cancellationToken);
}

/// <summary>
/// Model noi bo Application de tao operation-intent billing da validate.
/// </summary>
/// <param name="TenantId">Tenant so huu operation.</param>
/// <param name="OperationType">Loai operation billing.</param>
/// <param name="InvoiceId">Hoa don lien quan neu co.</param>
/// <param name="TargetPlanCode">Ma goi dich den neu co.</param>
/// <param name="RequestedBy">Actor tao operation.</param>
/// <param name="Reason">Ly do nghiep vu.</param>
public sealed record TenantBillingOperationCreateModel(
    Guid TenantId,
    string OperationType,
    Guid? InvoiceId,
    string? TargetPlanCode,
    string RequestedBy,
    string Reason);
