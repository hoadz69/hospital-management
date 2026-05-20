using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TenantService.Application.Domains;

namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Hosted worker doc queue SSL pending va goi Application handler trong scope rieng.
/// </summary>
public sealed class SslIssuanceBackgroundWorker : BackgroundService
{
    private const int MaxAttempts = 3;

    private readonly ISslIssuanceQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SslIssuanceBackgroundWorker> _logger;

    /// <summary>
    /// Khoi tao worker voi queue va scope factory cua Tenant Service.
    /// </summary>
    /// <param name="queue">Queue noi bo chua tenant/domain id can cap SSL.</param>
    /// <param name="scopeFactory">Factory tao scope moi cho tung item de dung scoped handler/repository.</param>
    /// <param name="logger">Logger structured, khong ghi secret/certificate/private key.</param>
    public SslIssuanceBackgroundWorker(
        ISslIssuanceQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<SslIssuanceBackgroundWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>
    /// Xu ly dung mot item queue; method public de unit test worker boundary khong can chay vong lap vo han.
    /// </summary>
    /// <param name="cancellationToken">Token huy dequeue/xu ly.</param>
    /// <returns>True neu da lay va xu ly mot item.</returns>
    public async Task<bool> ProcessOneAsync(CancellationToken cancellationToken)
    {
        var item = await _queue.DequeueAsync(cancellationToken);
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<TenantDomainOperationsHandler>();
            var result = await handler.ProcessPendingSslIssuanceAsync(
                item.TenantId,
                item.DomainId,
                cancellationToken);

            if (!result.IsSuccess)
            {
                await _queue.DeadLetterAsync(
                    new SslIssuanceDeadLetterItem(
                        item.TenantId,
                        item.DomainId,
                        item.Attempt,
                        result.Error.Code),
                    cancellationToken);
                _logger.LogWarning(
                    "SSL issuance worker dead-lettered domain {DomainId}: {ErrorCode}",
                    item.DomainId,
                    result.Error.Code);
                return false;
            }

            await _queue.CompleteAsync(item, cancellationToken);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (item.Attempt < MaxAttempts)
        {
            var nextAttempt = item.Attempt + 1;
            await _queue.EnqueueAsync(item with { Attempt = nextAttempt }, cancellationToken);
            _logger.LogWarning(
                ex,
                "SSL issuance worker requeued domain {DomainId} for attempt {Attempt}.",
                item.DomainId,
                nextAttempt);
            return false;
        }
        catch (Exception ex)
        {
            await _queue.DeadLetterAsync(
                new SslIssuanceDeadLetterItem(
                    item.TenantId,
                    item.DomainId,
                    item.Attempt,
                    ex.GetType().Name),
                cancellationToken);
            _logger.LogError(
                ex,
                "SSL issuance worker dead-lettered domain {DomainId} after {Attempt} attempts.",
                item.DomainId,
                item.Attempt);

            return false;
        }
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOneAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SSL issuance worker failed while processing queue item.");
            }
        }
    }
}
