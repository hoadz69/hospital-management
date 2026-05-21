using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TenantService.Application.Domains;

namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Hosted scheduler claim các certificate đã tới hạn renew và enqueue vào SSL issuance queue hiện có.
/// </summary>
public sealed class SslRenewalScheduler : BackgroundService
{
    private readonly ISslRenewalRepository _renewalRepository;
    private readonly ISslIssuanceQueue _queue;
    private readonly SslRenewalSchedulerOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SslRenewalScheduler> _logger;

    /// <summary>
    /// Khởi tạo scheduler với repository claim renewal và queue issuance dùng chung.
    /// </summary>
    /// <param name="renewalRepository">Repository claim domain tới hạn renew.</param>
    /// <param name="queue">Durable queue nhận work item renewal.</param>
    /// <param name="options">Cấu hình bật/tắt, batch và poll delay.</param>
    /// <param name="timeProvider">Clock UTC dùng cho query due renewal.</param>
    /// <param name="logger">Logger structured, không ghi certificate material hoặc secret.</param>
    public SslRenewalScheduler(
        ISslRenewalRepository renewalRepository,
        ISslIssuanceQueue queue,
        IOptions<SslRenewalSchedulerOptions> options,
        TimeProvider timeProvider,
        ILogger<SslRenewalScheduler> logger)
    {
        _renewalRepository = renewalRepository;
        _queue = queue;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    /// Chạy đúng một vòng claim/enqueue để unit test không cần chạy hosted loop vô hạn.
    /// </summary>
    /// <param name="cancellationToken">Token hủy query/enqueue.</param>
    /// <returns>Số renewal work item đã enqueue.</returns>
    public async Task<int> RunOnceAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            return 0;
        }

        var items = await _renewalRepository.ClaimDueSslRenewalsAsync(
            _timeProvider.GetUtcNow(),
            _options.BatchSize,
            cancellationToken);

        foreach (var item in items)
        {
            await _queue.EnqueueAsync(item, cancellationToken);
        }

        if (items.Count > 0)
        {
            _logger.LogInformation("SSL renewal scheduler enqueued {Count} domain renewals.", items.Count);
        }

        return items.Count;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SSL renewal scheduler failed while claiming due renewals.");
            }

            await Task.Delay(_options.PollDelay, stoppingToken);
        }
    }
}
