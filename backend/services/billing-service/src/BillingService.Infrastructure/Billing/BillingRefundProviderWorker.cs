using BillingService.Application.Billing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BillingService.Infrastructure.Billing;

/// <summary>
/// Hosted worker claim refund provider outbox và gọi payment provider qua scoped processor.
/// </summary>
public sealed class BillingRefundProviderWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly BillingRefundProviderWorkerOptions _options;
    private readonly ILogger<BillingRefundProviderWorker> _logger;

    /// <summary>
    /// Khởi tạo worker với scope factory và options đã validate.
    /// </summary>
    /// <param name="scopeFactory">Factory tạo scope mới cho processor/repository scoped.</param>
    /// <param name="options">Options điều khiển polling, processing lease và retry delay.</param>
    /// <param name="logger">Logger structured, không ghi secret/provider payload.</param>
    public BillingRefundProviderWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<BillingRefundProviderWorkerOptions> options,
        ILogger<BillingRefundProviderWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Xử lý tối đa một refund outbox để unit test worker không cần chạy vòng lặp vô hạn.
    /// </summary>
    /// <param name="cancellationToken">Token hủy claim/xử lý.</param>
    /// <returns>True nếu processor đã xử lý một outbox.</returns>
    public async Task<bool> ProcessOneAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<BillingRefundProviderProcessor>();
        return await processor.ProcessNextAsync(
            _options.ProcessingLease,
            _options.RetryDelay,
            cancellationToken);
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Billing refund provider worker is disabled.");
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
                _logger.LogError(ex, "Billing refund provider worker failed while processing outbox.");
                await Task.Delay(_options.PollDelay, stoppingToken);
            }
        }
    }
}
