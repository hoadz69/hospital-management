namespace TenantService.Application.Onboarding;

/// <summary>
/// Processor application claim một operation custom-domain và cập nhật trạng thái sau khi ghi domain registry.
/// </summary>
public class TenantOnboardingCustomDomainProcessor
{
    private readonly ITenantOnboardingOperationRepository _repository;
    private readonly IOnboardingCustomDomainClient _customDomainClient;

    /// <summary>
    /// Khởi tạo processor với repository operation và custom-domain client port.
    /// </summary>
    /// <param name="repository">Repository claim/completed/failed operation-intent.</param>
    /// <param name="customDomainClient">Client port đăng ký custom domain vào registry.</param>
    public TenantOnboardingCustomDomainProcessor(
        ITenantOnboardingOperationRepository repository,
        IOnboardingCustomDomainClient customDomainClient)
    {
        _repository = repository;
        _customDomainClient = customDomainClient;
    }

    /// <summary>
    /// Xử lý tối đa một operation custom-domain đang queued hoặc processing quá lease.
    /// </summary>
    /// <param name="processingLease">Thời gian lease tối đa trước khi operation processing được claim lại.</param>
    /// <param name="cancellationToken">Token hủy thao tác claim/registry/status update.</param>
    /// <returns>True nếu có operation được claim và xử lý.</returns>
    public virtual async Task<bool> ProcessNextAsync(TimeSpan processingLease, CancellationToken cancellationToken)
    {
        var item = await _repository.ClaimNextCustomDomainAsync(processingLease, cancellationToken);
        if (item is null)
        {
            return false;
        }

        OnboardingCustomDomainClientResult result;
        try
        {
            result = await _customDomainClient.RegisterCustomDomainAsync(item, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            result = OnboardingCustomDomainClientResult.Failure(
                "custom_domain.register.exception",
                $"Custom domain registration failed with {ex.GetType().Name}.");
        }

        if (result.IsSuccess)
        {
            await _repository.MarkCompletedAsync(item.OperationId, cancellationToken);
            return true;
        }

        await _repository.MarkFailedAsync(
            item.OperationId,
            NormalizeError(result.ErrorCode, "custom_domain.register.failed"),
            NormalizeError(result.ErrorMessage, "Custom domain registration failed."),
            cancellationToken);
        return true;
    }

    private static string NormalizeError(string? value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}
