namespace TenantService.Application.Domains;

/// <summary>
/// Port persistence cho scheduler tìm và claim domain đã tới hạn renew SSL.
/// </summary>
public interface ISslRenewalRepository
{
    /// <summary>
    /// Claim các domain đã tới hạn renew và chuyển sang trạng thái pending để worker xử lý.
    /// </summary>
    /// <param name="now">Thời điểm UTC dùng để so với `ssl_renewal_due_at_utc`.</param>
    /// <param name="batchSize">Số domain tối đa scheduler claim trong một vòng.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Danh sách work item an toàn để enqueue, chỉ gồm tenant/domain id và attempt.</returns>
    Task<IReadOnlyList<SslIssuanceWorkItem>> ClaimDueSslRenewalsAsync(
        DateTimeOffset now,
        int batchSize,
        CancellationToken cancellationToken);
}
