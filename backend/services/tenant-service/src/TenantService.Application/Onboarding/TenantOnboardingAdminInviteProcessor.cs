namespace TenantService.Application.Onboarding;

/// <summary>
/// Processor application claim một operation admin-invite và cập nhật trạng thái sau khi gọi Identity Service.
/// </summary>
public class TenantOnboardingAdminInviteProcessor
{
    private readonly ITenantOnboardingOperationRepository _repository;
    private readonly IOnboardingAdminInviteClient _inviteClient;

    /// <summary>
    /// Khởi tạo processor với repository operation và Identity invite client port.
    /// </summary>
    /// <param name="repository">Repository claim/completed/failed operation-intent.</param>
    /// <param name="inviteClient">Client port gọi Owner Clinic Admin invite contract.</param>
    public TenantOnboardingAdminInviteProcessor(
        ITenantOnboardingOperationRepository repository,
        IOnboardingAdminInviteClient inviteClient)
    {
        _repository = repository;
        _inviteClient = inviteClient;
    }

    /// <summary>
    /// Xử lý tối đa một operation admin-invite đang queued hoặc processing quá lease.
    /// </summary>
    /// <param name="processingLease">Thời gian lease tối đa trước khi operation processing được claim lại.</param>
    /// <param name="cancellationToken">Token hủy thao tác claim/outbound/status update.</param>
    /// <returns>True nếu có operation được claim và xử lý.</returns>
    public virtual async Task<bool> ProcessNextAsync(TimeSpan processingLease, CancellationToken cancellationToken)
    {
        var item = await _repository.ClaimNextAdminInviteAsync(processingLease, cancellationToken);
        if (item is null)
        {
            return false;
        }

        OnboardingAdminInviteClientResult result;
        try
        {
            result = await _inviteClient.CreateInviteAsync(item, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            result = OnboardingAdminInviteClientResult.Failure(
                "admin_invite.identity.exception",
                $"Identity clinic admin invite failed with {ex.GetType().Name}.");
        }

        if (result.IsSuccess)
        {
            await _repository.MarkCompletedAsync(item.OperationId, cancellationToken);
            return true;
        }

        await _repository.MarkFailedAsync(
            item.OperationId,
            NormalizeError(result.ErrorCode, "admin_invite.identity.failed"),
            NormalizeError(result.ErrorMessage, "Identity clinic admin invite failed."),
            cancellationToken);
        return true;
    }

    private static string NormalizeError(string? value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}
