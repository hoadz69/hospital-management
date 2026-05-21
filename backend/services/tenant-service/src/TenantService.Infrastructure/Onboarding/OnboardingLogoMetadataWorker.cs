using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TenantService.Application.Onboarding;

namespace TenantService.Infrastructure.Onboarding;

/// <summary>
/// Hosted worker claim operation logo-upload và đồng bộ metadata sang Website CMS qua scoped processor.
/// </summary>
public sealed class OnboardingLogoMetadataWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly OnboardingLogoMetadataWorkerOptions _options;
    private readonly ILogger<OnboardingLogoMetadataWorker> _logger;

    /// <summary>
    /// Khởi tạo worker với scope factory và options đã validate.
    /// </summary>
    /// <param name="scopeFactory">Factory tạo scope mới cho processor/repository scoped.</param>
    /// <param name="options">Options điều khiển polling và processing lease.</param>
    /// <param name="logger">Logger structured, không ghi secret/header/provider payload.</param>
    public OnboardingLogoMetadataWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<OnboardingLogoMetadataWorkerOptions> options,
        ILogger<OnboardingLogoMetadataWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Xử lý tối đa một operation để unit test worker không cần chạy vòng lặp vô hạn.
    /// </summary>
    /// <param name="cancellationToken">Token hủy claim/xử lý.</param>
    /// <returns>True nếu processor đã xử lý một operation.</returns>
    public async Task<bool> ProcessOneAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<TenantOnboardingLogoMetadataProcessor>();
        return await processor.ProcessNextAsync(_options.ProcessingLease, cancellationToken);
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Onboarding logo metadata worker is disabled.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var processed = await ProcessOneAsync(stoppingToken);
                if (!processed)
                {
                    await Task.Delay(_options.PollDelay, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Onboarding logo metadata worker failed while processing operation.");
                await Task.Delay(_options.PollDelay, stoppingToken);
            }
        }
    }
}
