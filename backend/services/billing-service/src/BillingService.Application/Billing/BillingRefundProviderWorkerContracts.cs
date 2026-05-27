namespace BillingService.Application.Billing;

/// <summary>
/// Work item refund provider outbox đã được claim để worker payment provider xử lý ngoài request lifecycle.
/// </summary>
/// <param name="OutboxId">Định danh outbox đang được worker xử lý.</param>
/// <param name="TenantId">Tenant sở hữu refund provider outbox.</param>
/// <param name="OperationId">Operation-intent refund gốc tạo ra outbox.</param>
/// <param name="RefundLedgerId">Refund ledger cần cập nhật khi provider hoàn tất hoặc thất bại.</param>
/// <param name="InvoiceId">Hóa đơn được yêu cầu refund.</param>
/// <param name="ProviderPayloadJson">Payload an toàn để provider client dựng request, không chứa secret.</param>
/// <param name="AttemptCount">Số lần outbox đã được claim sau lần claim hiện tại.</param>
public sealed record BillingRefundProviderWorkItem(
    Guid OutboxId,
    Guid TenantId,
    Guid OperationId,
    Guid RefundLedgerId,
    Guid InvoiceId,
    string ProviderPayloadJson,
    int AttemptCount);

/// <summary>
/// Kết quả gọi payment provider đã được làm sạch để ghi audit outbox.
/// </summary>
/// <param name="IsSuccess">Cho biết provider đã chấp nhận refund hay chưa.</param>
/// <param name="ProviderReference">Mã tham chiếu an toàn từ provider nếu thành công.</param>
/// <param name="ErrorCode">Mã lỗi an toàn nếu provider từ chối hoặc client chưa sẵn sàng.</param>
/// <param name="ErrorMessage">Thông điệp lỗi an toàn, không chứa secret/raw provider payload.</param>
public sealed record BillingRefundProviderResult(
    bool IsSuccess,
    string? ProviderReference,
    string? ErrorCode,
    string? ErrorMessage)
{
    /// <summary>
    /// Tạo kết quả thành công với provider reference đã làm sạch.
    /// </summary>
    /// <param name="providerReference">Mã tham chiếu provider an toàn cho operator đối chiếu.</param>
    /// <returns>Kết quả success cho processor.</returns>
    public static BillingRefundProviderResult Success(string providerReference)
    {
        return new BillingRefundProviderResult(true, providerReference, null, null);
    }

    /// <summary>
    /// Tạo kết quả thất bại với lỗi an toàn.
    /// </summary>
    /// <param name="errorCode">Mã lỗi ngắn, không chứa dữ liệu nhạy cảm.</param>
    /// <param name="errorMessage">Thông điệp lỗi an toàn cho operator.</param>
    /// <returns>Kết quả failure cho processor.</returns>
    public static BillingRefundProviderResult Failure(string errorCode, string errorMessage)
    {
        return new BillingRefundProviderResult(false, null, errorCode, errorMessage);
    }
}

/// <summary>
/// Port persistence riêng cho worker claim và cập nhật refund provider outbox.
/// </summary>
public interface IBillingRefundProviderOutboxWorkerRepository
{
    /// <summary>
    /// Claim tối đa một refund provider outbox đang queued hoặc claimed quá lease.
    /// </summary>
    /// <param name="processingLease">Thời gian lease tối đa trước khi outbox claimed được claim lại.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Work item cần xử lý, hoặc null nếu chưa có outbox phù hợp.</returns>
    Task<BillingRefundProviderWorkItem?> ClaimNextRefundAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đánh dấu refund provider outbox đã gửi và cập nhật ledger/operation liên quan trong transaction.
    /// </summary>
    /// <param name="outboxId">Outbox đã được provider xử lý thành công.</param>
    /// <param name="refundLedgerId">Refund ledger tương ứng cần chuyển sang settled.</param>
    /// <param name="operationId">Operation-intent refund gốc cần chuyển sang completed.</param>
    /// <param name="providerReference">Mã tham chiếu provider an toàn để lưu audit.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    Task MarkRefundSentAsync(
        Guid outboxId,
        Guid refundLedgerId,
        Guid operationId,
        string providerReference,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đánh dấu refund provider outbox thất bại và đặt lịch retry provider-free.
    /// </summary>
    /// <param name="outboxId">Outbox đang claimed nhưng provider/client thất bại.</param>
    /// <param name="refundLedgerId">Refund ledger tương ứng cần ghi trạng thái failed.</param>
    /// <param name="operationId">Operation-intent refund gốc cần ghi trạng thái failed.</param>
    /// <param name="errorCode">Mã lỗi an toàn.</param>
    /// <param name="errorMessage">Thông điệp lỗi an toàn.</param>
    /// <param name="retryDelay">Khoảng chờ trước lần retry provider tiếp theo.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    Task MarkRefundFailedAsync(
        Guid outboxId,
        Guid refundLedgerId,
        Guid operationId,
        string errorCode,
        string errorMessage,
        TimeSpan retryDelay,
        CancellationToken cancellationToken);
}

/// <summary>
/// Port gọi payment provider để thực thi refund sau khi outbox đã được claim.
/// </summary>
public interface IBillingRefundProviderClient
{
    /// <summary>
    /// Gửi refund request tới provider từ work item đã claim.
    /// </summary>
    /// <param name="item">Refund provider outbox đã claim, gồm payload đã làm sạch.</param>
    /// <param name="cancellationToken">Token hủy thao tác provider.</param>
    /// <returns>Kết quả provider đã được làm sạch để ghi audit.</returns>
    Task<BillingRefundProviderResult> RefundAsync(
        BillingRefundProviderWorkItem item,
        CancellationToken cancellationToken);
}
