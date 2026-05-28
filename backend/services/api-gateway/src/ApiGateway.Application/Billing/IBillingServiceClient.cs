using ClinicSaaS.Contracts.Billing;

namespace ApiGateway.Application.Billing;

/// <summary>
/// Port HTTP client de API Gateway forward Owner billing requests sang BillingService.
/// </summary>
public interface IBillingServiceClient
{
    /// <summary>
    /// Forward GET billing detail read-only cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang xem billing.</param>
    /// <param name="paymentStatus">Trạng thái payment cần lọc trong snapshot, null để trả mọi payment.</param>
    /// <param name="paymentMethod">Phương thức payment cần lọc trong snapshot, null để trả mọi payment method.</param>
    /// <param name="paymentWindow">Khoảng thời gian payment cần lọc trong snapshot, null để trả mọi thời điểm thanh toán.</param>
    /// <param name="paymentAmountBand">Nhóm số tiền payment cần lọc trong snapshot, null để trả mọi số tiền.</param>
    /// <param name="invoiceStatus">Trạng thái invoice cần lọc trong snapshot, null để trả mọi invoice.</param>
    /// <param name="invoiceDueState">Nhóm ngày đến hạn invoice cần lọc trong snapshot, null để trả mọi ngày đến hạn.</param>
    /// <param name="invoiceIssuedWindow">Khoảng thời gian phát hành invoice cần lọc trong snapshot, null để trả mọi ngày phát hành.</param>
    /// <param name="invoiceAmountBand">Nhóm số tiền invoice cần lọc trong snapshot, null để trả mọi số tiền invoice.</param>
    /// <param name="planChangeToPlan">Mã gói đích cần lọc trong lịch sử đổi gói, null để trả mọi lịch sử đổi gói.</param>
    /// <param name="planChangeFromPlan">Mã gói nguồn cần lọc trong lịch sử đổi gói, null để trả mọi lịch sử đổi gói.</param>
    /// <param name="planChangeReason">Lý do đổi gói cần lọc trong lịch sử đổi gói, null để trả mọi lý do.</param>
    /// <param name="planChangeDirection">Hướng đổi gói cần lọc trong lịch sử đổi gói, null để trả mọi hướng.</param>
    /// <param name="planChangeWindow">Khoảng thời gian đổi gói cần lọc trong lịch sử đổi gói, null để trả mọi thời gian đổi gói.</param>
    /// <param name="usageMetric">Metric usage cần lọc trong snapshot, null để trả mọi metric.</param>
    /// <param name="usageLimitState">Trạng thái so với giới hạn gói cần lọc trong snapshot, null để trả mọi usage.</param>
    /// <param name="usageUnit">Đơn vị usage cần lọc trong snapshot, null để trả mọi đơn vị.</param>
    /// <param name="ownerRole">Role Owner tu request header de Billing Service enforce cross-tenant scope.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> GetTenantBillingAsync(
        Guid tenantId,
        string? paymentStatus,
        string? paymentMethod,
        string? paymentWindow,
        string? paymentAmountBand,
        string? invoiceStatus,
        string? invoiceDueState,
        string? invoiceIssuedWindow,
        string? invoiceAmountBand,
        string? planChangeToPlan,
        string? planChangeFromPlan,
        string? planChangeReason,
        string? planChangeDirection,
        string? planChangeWindow,
        string? usageMetric,
        string? usageLimitState,
        string? usageUnit,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiết invoice billing read-only của một tenant.
    /// </summary>
    /// <param name="tenantId">Tenant mà Owner Admin đang xem invoice.</param>
    /// <param name="invoiceId">Dinh danh invoice cần đọc trong tenant scope.</param>
    /// <param name="ownerRole">Role Owner từ request header để Billing Service enforce cross-tenant scope.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ BillingService.</returns>
    Task<HttpResponseMessage> GetTenantBillingInvoiceAsync(
        Guid tenantId,
        Guid invoiceId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiết payment/receipt billing read-only của một tenant.
    /// </summary>
    /// <param name="tenantId">Tenant mà Owner Admin đang xem payment receipt.</param>
    /// <param name="paymentId">Dinh danh payment cần đọc trong tenant scope.</param>
    /// <param name="ownerRole">Role Owner từ request header để Billing Service enforce cross-tenant scope.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ BillingService.</returns>
    Task<HttpResponseMessage> GetTenantBillingPaymentAsync(
        Guid tenantId,
        Guid paymentId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiết lịch sử đổi gói billing read-only của một tenant.
    /// </summary>
    /// <param name="tenantId">Tenant mà Owner Admin đang xem lịch sử đổi gói.</param>
    /// <param name="planChangeId">Dinh danh row đổi gói cần đọc trong tenant scope.</param>
    /// <param name="ownerRole">Role Owner từ request header để Billing Service enforce cross-tenant scope.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ BillingService.</returns>
    Task<HttpResponseMessage> GetTenantBillingPlanChangeAsync(
        Guid tenantId,
        Guid planChangeId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiết usage snapshot billing read-only của một tenant.
    /// </summary>
    /// <param name="tenantId">Tenant mà Owner Admin đang xem usage.</param>
    /// <param name="usageId">Dinh danh usage snapshot cần đọc trong tenant scope.</param>
    /// <param name="ownerRole">Role Owner từ request header để Billing Service enforce cross-tenant scope.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ BillingService.</returns>
    Task<HttpResponseMessage> GetTenantBillingUsageAsync(
        Guid tenantId,
        Guid usageId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST billing operation-intent cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin tao operation.</param>
    /// <param name="operationType">Loai operation: export, reminder, refund, plan-change, suspension-review.</param>
    /// <param name="request">Payload operation-intent.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> CreateBillingOperationAsync(
        Guid tenantId,
        string operationType,
        TenantBillingOperationRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET danh sach billing operation-intent cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang xem operation.</param>
    /// <param name="limit">So dong toi da can doc, null de Billing Service dung mac dinh.</param>
    /// <param name="status">Trang thai operation can loc, null neu doc moi trang thai.</param>
    /// <param name="operationType">Loai operation can loc, null neu doc moi loai.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> ListBillingOperationsAsync(
        Guid tenantId,
        int? limit,
        string? status,
        string? operationType,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET summary billing operation-intent cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang xem operation summary.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> GetBillingOperationSummaryAsync(
        Guid tenantId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiet billing operation-intent cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang xem operation.</param>
    /// <param name="operationId">Dinh danh operation intent can doc trong tenant scope.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> GetBillingOperationAsync(
        Guid tenantId,
        Guid operationId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET metadata JSON cua billing operation-intent trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang xem operation.</param>
    /// <param name="operationId">Dinh danh operation intent can doc metadata.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> GetBillingOperationMetadataAsync(
        Guid tenantId,
        Guid operationId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST huy billing operation-intent non-refund cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang thao tac operation.</param>
    /// <param name="operationId">Dinh danh operation intent can huy trong tenant scope.</param>
    /// <param name="request">Payload ly do va actor huy operation intent.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> CancelBillingOperationAsync(
        Guid tenantId,
        Guid operationId,
        TenantBillingOperationCancelRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST dua billing operation-intent non-refund ve queue retry.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang thao tac operation.</param>
    /// <param name="operationId">Dinh danh operation intent can retry trong tenant scope.</param>
    /// <param name="request">Payload ly do va actor retry operation intent.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> RetryBillingOperationAsync(
        Guid tenantId,
        Guid operationId,
        TenantBillingOperationRetryRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET refund ledger provider-free cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang xem refund ledger.</param>
    /// <param name="limit">So dong toi da can doc, null de Billing Service dung mac dinh.</param>
    /// <param name="status">Trang thai refund ledger can loc, null neu doc moi trang thai.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> ListBillingRefundLedgerAsync(
        Guid tenantId,
        int? limit,
        string? status,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET summary refund ledger provider-free cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang xem refund ledger summary.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> GetBillingRefundLedgerSummaryAsync(
        Guid tenantId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiet refund ledger provider-free cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang xem refund ledger.</param>
    /// <param name="refundLedgerId">Dinh danh refund ledger can doc trong tenant scope.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> GetBillingRefundLedgerAsync(
        Guid tenantId,
        Guid refundLedgerId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET refund provider outbox provider-free cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang xem refund provider outbox.</param>
    /// <param name="limit">So dong toi da can doc, null de Billing Service dung mac dinh.</param>
    /// <param name="status">Trang thai refund provider outbox can loc, null de Billing Service tra tat ca.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> ListBillingRefundProviderOutboxAsync(
        Guid tenantId,
        int? limit,
        string? status,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET summary refund provider outbox cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang xem provider queue summary.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> GetBillingRefundProviderOutboxSummaryAsync(
        Guid tenantId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiet refund provider outbox provider-free cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang xem refund provider outbox.</param>
    /// <param name="outboxId">Dinh danh outbox can doc trong tenant scope.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> GetBillingRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST retry provider-free cho mot refund provider outbox trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang thao tac refund provider outbox.</param>
    /// <param name="outboxId">Dinh danh outbox can dua ve queue retry.</param>
    /// <param name="request">Ly do va actor retry do Owner Admin gui len.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> RetryBillingRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        TenantBillingRefundProviderOutboxRetryRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST cancel provider-free cho mot refund provider outbox trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang thao tac refund provider outbox.</param>
    /// <param name="outboxId">Dinh danh outbox can huy.</param>
    /// <param name="request">Ly do va actor huy queue do Owner Admin gui len.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> CancelBillingRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        TenantBillingRefundProviderOutboxCancelRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);
}
