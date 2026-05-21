namespace TenantService.Application.Onboarding;

/// <summary>
/// Processor application claim một operation template-apply và cập nhật trạng thái sau khi gọi Template Service.
/// </summary>
public class TenantOnboardingTemplateApplyProcessor
{
    private readonly ITenantOnboardingOperationRepository _repository;
    private readonly IOnboardingTemplateApplyClient _templateClient;

    /// <summary>
    /// Khởi tạo processor với repository operation và Template Service client port.
    /// </summary>
    /// <param name="repository">Repository claim/completed/failed operation-intent.</param>
    /// <param name="templateClient">Client port gọi Owner Template apply contract.</param>
    public TenantOnboardingTemplateApplyProcessor(
        ITenantOnboardingOperationRepository repository,
        IOnboardingTemplateApplyClient templateClient)
    {
        _repository = repository;
        _templateClient = templateClient;
    }

    /// <summary>
    /// Xử lý tối đa một operation template-apply đang queued hoặc processing quá lease.
    /// </summary>
    /// <param name="processingLease">Thời gian lease tối đa trước khi operation processing được claim lại.</param>
    /// <param name="cancellationToken">Token hủy thao tác claim/outbound/status update.</param>
    /// <returns>True nếu có operation được claim và xử lý.</returns>
    public virtual async Task<bool> ProcessNextAsync(TimeSpan processingLease, CancellationToken cancellationToken)
    {
        var item = await _repository.ClaimNextTemplateApplyAsync(processingLease, cancellationToken);
        if (item is null)
        {
            return false;
        }

        OnboardingTemplateApplyClientResult result;
        try
        {
            result = await _templateClient.ApplyTemplateAsync(item, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            result = OnboardingTemplateApplyClientResult.Failure(
                "template.apply.exception",
                $"Template apply client failed with {ex.GetType().Name}.");
        }

        if (result.IsSuccess)
        {
            await _repository.MarkCompletedAsync(item.OperationId, cancellationToken);
            return true;
        }

        await _repository.MarkFailedAsync(
            item.OperationId,
            NormalizeError(result.ErrorCode, "template.apply.failed"),
            NormalizeError(result.ErrorMessage, "Template apply failed."),
            cancellationToken);
        return true;
    }

    private static string NormalizeError(string? value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}
