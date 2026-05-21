namespace IdentityService.Application.Invites;

/// <summary>
/// Application processor gửi một email invite Clinic Admin từ outbox đã claim.
/// </summary>
public class ClinicAdminInviteDeliveryProcessor
{
    private readonly IClinicAdminInviteDeliveryRepository _repository;
    private readonly IClinicAdminInviteEmailSender _emailSender;
    private readonly IPasswordSetupLinkBuilder _linkBuilder;

    /// <summary>
    /// Khởi tạo processor với persistence, email provider port và link builder.
    /// </summary>
    /// <param name="repository">Repository claim outbox và cập nhật trạng thái delivery.</param>
    /// <param name="emailSender">Port gửi email invite qua provider.</param>
    /// <param name="linkBuilder">Port dựng setup link từ token mới cấp.</param>
    public ClinicAdminInviteDeliveryProcessor(
        IClinicAdminInviteDeliveryRepository repository,
        IClinicAdminInviteEmailSender emailSender,
        IPasswordSetupLinkBuilder linkBuilder)
    {
        _repository = repository;
        _emailSender = emailSender;
        _linkBuilder = linkBuilder;
    }

    /// <summary>
    /// Xử lý tối đa một outbox email invite.
    /// </summary>
    /// <param name="processingLease">Thời gian lease tối đa cho message processing.</param>
    /// <param name="tokenTtl">Thời gian sống của token đặt mật khẩu mới cấp.</param>
    /// <param name="cancellationToken">Token hủy claim/token/provider/status update.</param>
    /// <returns>True nếu có message được claim và xử lý.</returns>
    public virtual async Task<bool> ProcessNextAsync(
        TimeSpan processingLease,
        TimeSpan tokenTtl,
        CancellationToken cancellationToken)
    {
        var item = await _repository.ClaimNextEmailAsync(processingLease, cancellationToken);
        if (item is null)
        {
            return false;
        }

        PasswordSetupTokenIssue token;
        try
        {
            token = await _repository.CreatePasswordSetupTokenAsync(
                item.TenantId,
                item.UserId,
                tokenTtl,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            await _repository.MarkEmailFailedAsync(
                item.OutboxId,
                "invite_email.token_issue.exception",
                $"Invite email token issue failed with {ex.GetType().Name}.",
                cancellationToken);
            return true;
        }

        var setupUrl = _linkBuilder.BuildSetupLink(token.TokenId, token.RawToken);
        var message = new ClinicAdminInviteEmailMessage(
            item.TenantId,
            item.InviteId,
            item.RecipientEmail,
            item.TemplateKey,
            setupUrl,
            token.ExpiresAtUtc);

        InviteEmailSendResult result;
        try
        {
            result = await _emailSender.SendAsync(message, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            result = InviteEmailSendResult.Failure(
                "invite_email.provider.exception",
                $"Invite email provider failed with {ex.GetType().Name}.");
        }

        if (result.IsSuccess)
        {
            await _repository.MarkEmailSentAsync(
                item.OutboxId,
                item.InviteId,
                token.TokenId,
                cancellationToken);
            return true;
        }

        await _repository.MarkEmailFailedAsync(
            item.OutboxId,
            NormalizeError(result.ErrorCode, "invite_email.provider.failed"),
            NormalizeError(result.ErrorMessage, "Invite email provider failed."),
            cancellationToken);
        return true;
    }

    private static string NormalizeError(string? value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}
