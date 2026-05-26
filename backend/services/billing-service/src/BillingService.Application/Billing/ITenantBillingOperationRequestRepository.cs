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
    /// Doc cac operation-intent cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant can doc operation intents.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Danh sach operation cua tenant.</returns>
    Task<IReadOnlyCollection<TenantBillingOperationResponse>> ListAsync(
        Guid tenantId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Doc refund ledger provider-free cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant can doc refund ledger.</param>
    /// <param name="limit">So dong toi da can tra ve sau khi Application clamp.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Danh sach refund ledger moi nhat cua tenant.</returns>
    Task<IReadOnlyCollection<TenantBillingRefundLedgerResponse>> ListRefundLedgerAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>
    /// Doc refund provider outbox provider-free cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant can doc refund provider outbox.</param>
    /// <param name="limit">So dong toi da can tra ve sau khi Application clamp.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Danh sach refund provider outbox moi nhat cua tenant.</returns>
    Task<IReadOnlyCollection<TenantBillingRefundProviderOutboxResponse>> ListRefundProviderOutboxAsync(
        Guid tenantId,
        int limit,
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
