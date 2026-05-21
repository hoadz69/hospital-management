namespace IdentityService.Application.Invites;

/// <summary>
/// Work item đã claim từ outbox để gửi email invite Clinic Admin.
/// </summary>
/// <param name="OutboxId">Định danh message outbox đang xử lý.</param>
/// <param name="TenantId">Tenant nhận lời mời.</param>
/// <param name="InviteId">Lời mời gốc cần cập nhật trạng thái.</param>
/// <param name="UserId">User pending được cấp link đặt mật khẩu.</param>
/// <param name="RecipientEmail">Email người nhận lời mời.</param>
/// <param name="TemplateKey">Template email cần dùng khi gọi provider.</param>
public sealed record ClinicAdminInviteDeliveryWorkItem(
    Guid OutboxId,
    Guid TenantId,
    Guid InviteId,
    Guid UserId,
    string RecipientEmail,
    string TemplateKey);

/// <summary>
/// Token đặt mật khẩu vừa được cấp cho email invite; raw token chỉ tồn tại trong bộ nhớ.
/// </summary>
/// <param name="TokenId">Định danh token được đưa vào setup link.</param>
/// <param name="RawToken">Raw token dùng một lần để gửi qua email, không persist vào DB/log.</param>
/// <param name="ExpiresAtUtc">Thời điểm token hết hạn theo UTC.</param>
public sealed record PasswordSetupTokenIssue(
    Guid TokenId,
    string RawToken,
    DateTimeOffset ExpiresAtUtc);

/// <summary>
/// Nội dung email invite đã dựng xong trước khi gọi provider.
/// </summary>
/// <param name="TenantId">Tenant nhận lời mời.</param>
/// <param name="InviteId">Lời mời gốc để provider/audit correlate.</param>
/// <param name="RecipientEmail">Email người nhận.</param>
/// <param name="TemplateKey">Template email provider cần dùng.</param>
/// <param name="SetupUrl">URL đặt mật khẩu chứa token dùng một lần.</param>
/// <param name="ExpiresAtUtc">Thời điểm link hết hạn theo UTC.</param>
public sealed record ClinicAdminInviteEmailMessage(
    Guid TenantId,
    Guid InviteId,
    string RecipientEmail,
    string TemplateKey,
    string SetupUrl,
    DateTimeOffset ExpiresAtUtc);

/// <summary>
/// Kết quả gửi email invite đã được làm sạch để ghi vào outbox metadata.
/// </summary>
/// <param name="IsSuccess">Cho biết provider đã nhận email để gửi hay chưa.</param>
/// <param name="ErrorCode">Mã lỗi an toàn nếu provider từ chối.</param>
/// <param name="ErrorMessage">Thông điệp lỗi an toàn, không chứa secret/raw payload.</param>
public sealed record InviteEmailSendResult(
    bool IsSuccess,
    string? ErrorCode,
    string? ErrorMessage)
{
    /// <summary>
    /// Tạo kết quả gửi email thành công.
    /// </summary>
    /// <returns>Kết quả success cho processor.</returns>
    public static InviteEmailSendResult Success()
    {
        return new InviteEmailSendResult(true, null, null);
    }

    /// <summary>
    /// Tạo kết quả gửi email thất bại với lỗi an toàn.
    /// </summary>
    /// <param name="errorCode">Mã lỗi ngắn, không chứa dữ liệu nhạy cảm.</param>
    /// <param name="errorMessage">Thông điệp lỗi an toàn cho operator.</param>
    /// <returns>Kết quả failure cho processor.</returns>
    public static InviteEmailSendResult Failure(string errorCode, string errorMessage)
    {
        return new InviteEmailSendResult(false, errorCode, errorMessage);
    }
}

/// <summary>
/// Port persistence cho worker gửi email invite Clinic Admin.
/// </summary>
public interface IClinicAdminInviteDeliveryRepository
{
    /// <summary>
    /// Claim tối đa một email invite đang queued hoặc processing quá lease.
    /// </summary>
    /// <param name="processingLease">Thời gian lease tối đa trước khi message processing được claim lại.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Work item cần xử lý, hoặc null nếu chưa có message phù hợp.</returns>
    Task<ClinicAdminInviteDeliveryWorkItem?> ClaimNextEmailAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken);

    /// <summary>
    /// Revoke token active cũ của user và cấp token đặt mật khẩu mới cho email sắp gửi.
    /// </summary>
    /// <param name="tenantId">Tenant scope của user/token.</param>
    /// <param name="userId">User pending cần cấp token.</param>
    /// <param name="ttl">Thời gian sống của token.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Token mới gồm raw token chỉ dùng trong bộ nhớ để dựng email link.</returns>
    Task<PasswordSetupTokenIssue> CreatePasswordSetupTokenAsync(
        Guid tenantId,
        Guid userId,
        TimeSpan ttl,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đánh dấu outbox đã gửi và cập nhật lời mời gốc sang trạng thái sent.
    /// </summary>
    /// <param name="outboxId">Message outbox đã xử lý.</param>
    /// <param name="inviteId">Lời mời gốc đã gửi email.</param>
    /// <param name="setupTokenId">Token id đã gửi trong link để ghi audit an toàn.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    Task MarkEmailSentAsync(
        Guid outboxId,
        Guid inviteId,
        Guid setupTokenId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đánh dấu outbox gửi thất bại với lỗi đã làm sạch.
    /// </summary>
    /// <param name="outboxId">Message outbox gửi thất bại.</param>
    /// <param name="errorCode">Mã lỗi an toàn.</param>
    /// <param name="errorMessage">Thông điệp lỗi an toàn.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    Task MarkEmailFailedAsync(
        Guid outboxId,
        string errorCode,
        string errorMessage,
        CancellationToken cancellationToken);
}

/// <summary>
/// Port dựng setup link từ token đặt mật khẩu mới cấp.
/// </summary>
public interface IPasswordSetupLinkBuilder
{
    /// <summary>
    /// Dựng URL đặt mật khẩu chứa token id và raw token dùng một lần.
    /// </summary>
    /// <param name="tokenId">Định danh token đặt mật khẩu.</param>
    /// <param name="rawToken">Raw token chỉ dùng trong link email.</param>
    /// <returns>URL người nhận mở để hoàn tất đặt mật khẩu.</returns>
    string BuildSetupLink(Guid tokenId, string rawToken);
}

/// <summary>
/// Port gửi email invite qua provider đã cấu hình.
/// </summary>
public interface IClinicAdminInviteEmailSender
{
    /// <summary>
    /// Gửi email invite đã có setup link.
    /// </summary>
    /// <param name="message">Nội dung email không chứa secret ngoài setup link gửi cho đúng người nhận.</param>
    /// <param name="cancellationToken">Token hủy thao tác provider.</param>
    /// <returns>Kết quả provider đã được làm sạch.</returns>
    Task<InviteEmailSendResult> SendAsync(
        ClinicAdminInviteEmailMessage message,
        CancellationToken cancellationToken);
}
