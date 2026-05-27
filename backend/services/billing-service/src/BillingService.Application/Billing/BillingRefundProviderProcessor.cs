namespace BillingService.Application.Billing;

/// <summary>
/// Application processor claim một refund provider outbox và cập nhật trạng thái sau khi gọi payment provider.
/// </summary>
public class BillingRefundProviderProcessor
{
    private readonly IBillingRefundProviderOutboxWorkerRepository _repository;
    private readonly IBillingRefundProviderClient _providerClient;

    /// <summary>
    /// Khởi tạo processor với repository outbox và payment provider port.
    /// </summary>
    /// <param name="repository">Repository claim/completed/failed refund provider outbox.</param>
    /// <param name="providerClient">Port gọi payment provider đã được cấu hình bởi Infrastructure.</param>
    public BillingRefundProviderProcessor(
        IBillingRefundProviderOutboxWorkerRepository repository,
        IBillingRefundProviderClient providerClient)
    {
        _repository = repository;
        _providerClient = providerClient;
    }

    /// <summary>
    /// Xử lý tối đa một refund provider outbox đang queued hoặc claimed quá lease.
    /// </summary>
    /// <param name="processingLease">Thời gian lease tối đa trước khi outbox claimed được claim lại.</param>
    /// <param name="retryDelay">Khoảng chờ trước lần retry tiếp theo nếu provider thất bại.</param>
    /// <param name="cancellationToken">Token hủy thao tác claim/provider/status update.</param>
    /// <returns>True nếu có outbox được claim và xử lý.</returns>
    public virtual async Task<bool> ProcessNextAsync(
        TimeSpan processingLease,
        TimeSpan retryDelay,
        CancellationToken cancellationToken)
    {
        var item = await _repository.ClaimNextRefundAsync(processingLease, cancellationToken);
        if (item is null)
        {
            return false;
        }

        BillingRefundProviderResult result;
        try
        {
            result = await _providerClient.RefundAsync(item, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            result = BillingRefundProviderResult.Failure(
                "billing_refund_provider.exception",
                $"Billing refund provider failed with {ex.GetType().Name}.");
        }

        if (result.IsSuccess)
        {
            await _repository.MarkRefundSentAsync(
                item.OutboxId,
                item.RefundLedgerId,
                item.OperationId,
                NormalizeError(result.ProviderReference, "provider-accepted"),
                cancellationToken);
            return true;
        }

        await _repository.MarkRefundFailedAsync(
            item.OutboxId,
            item.RefundLedgerId,
            item.OperationId,
            NormalizeError(result.ErrorCode, "billing_refund_provider.failed"),
            NormalizeError(result.ErrorMessage, "Billing refund provider failed."),
            retryDelay,
            cancellationToken);
        return true;
    }

    private static string NormalizeError(string? value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}
