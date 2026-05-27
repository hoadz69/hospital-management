using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NotificationService.Application.Notifications;

namespace NotificationService.Infrastructure.Delivery;

/// <summary>
/// Hosted worker claim notification delivery outbox và gọi provider qua scoped processor.
/// </summary>
public sealed class NotificationDeliveryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly NotificationDeliveryWorkerOptions _options;
    private readonly ILogger<NotificationDeliveryWorker> _logger;

    /// <summary>
    /// Khởi tạo worker với scope factory và options đã validate.
    /// </summary>
    /// <param name="scopeFactory">Factory tạo scope mới cho processor/repository scoped.</param>
    /// <param name="options">Options điều khiển polling và processing lease.</param>
    /// <param name="logger">Logger structured, không ghi secret/provider payload.</param>
    public NotificationDeliveryWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<NotificationDeliveryWorkerOptions> options,
        ILogger<NotificationDeliveryWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Xử lý tối đa một delivery outbox để unit test worker không cần chạy vòng lặp vô hạn.
    /// </summary>
    /// <param name="cancellationToken">Token hủy claim/xử lý.</param>
    /// <returns>True nếu processor đã xử lý một outbox.</returns>
    public async Task<bool> ProcessOneAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<NotificationDeliveryProcessor>();
        return await processor.ProcessNextAsync(_options.ProcessingLease, cancellationToken);
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Notification delivery worker is disabled.");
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
                _logger.LogError(ex, "Notification delivery worker failed while processing outbox.");
                await Task.Delay(_options.PollDelay, stoppingToken);
            }
        }
    }
}
