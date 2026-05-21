namespace TenantService.Application.Onboarding;

/// <summary>
/// Processor application claim một operation logo-upload và cập nhật trạng thái sau khi đồng bộ Website CMS metadata.
/// </summary>
public class TenantOnboardingLogoMetadataProcessor
{
    private readonly ITenantOnboardingOperationRepository _repository;
    private readonly IOnboardingLogoMetadataClient _logoClient;

    /// <summary>
    /// Khởi tạo processor với repository operation và logo metadata client port.
    /// </summary>
    /// <param name="repository">Repository claim/completed/failed operation-intent.</param>
    /// <param name="logoClient">Client port đồng bộ logo metadata vào Website CMS.</param>
    public TenantOnboardingLogoMetadataProcessor(
        ITenantOnboardingOperationRepository repository,
        IOnboardingLogoMetadataClient logoClient)
    {
        _repository = repository;
        _logoClient = logoClient;
    }

    /// <summary>
    /// Xử lý tối đa một operation logo-upload đang queued hoặc processing quá lease.
    /// </summary>
    /// <param name="processingLease">Thời gian lease tối đa trước khi operation processing được claim lại.</param>
    /// <param name="cancellationToken">Token hủy thao tác claim/outbound/status update.</param>
    /// <returns>True nếu có operation được claim và xử lý.</returns>
    public virtual async Task<bool> ProcessNextAsync(TimeSpan processingLease, CancellationToken cancellationToken)
    {
        var item = await _repository.ClaimNextLogoUploadAsync(processingLease, cancellationToken);
        if (item is null)
        {
            return false;
        }

        OnboardingLogoMetadataClientResult result;
        try
        {
            result = await _logoClient.SyncLogoMetadataAsync(item, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            result = OnboardingLogoMetadataClientResult.Failure(
                "logo.metadata.exception",
                $"Logo metadata sync failed with {ex.GetType().Name}.");
        }

        if (result.IsSuccess)
        {
            await _repository.MarkCompletedAsync(item.OperationId, cancellationToken);
            return true;
        }

        await _repository.MarkFailedAsync(
            item.OperationId,
            NormalizeError(result.ErrorCode, "logo.metadata.failed"),
            NormalizeError(result.ErrorMessage, "Logo metadata sync failed."),
            cancellationToken);
        return true;
    }

    private static string NormalizeError(string? value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}
