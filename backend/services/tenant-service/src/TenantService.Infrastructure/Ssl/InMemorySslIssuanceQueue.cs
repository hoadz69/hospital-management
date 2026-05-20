using System.Collections.Concurrent;
using System.Threading.Channels;
using TenantService.Application.Domains;

namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Queue noi bo trong process cho SSL issuance MVP; chua thay the durable queue khi scale production.
/// </summary>
public sealed class InMemorySslIssuanceQueue : ISslIssuanceQueue
{
    private readonly ConcurrentQueue<SslIssuanceDeadLetterItem> _deadLetters = new();
    private readonly ConcurrentQueue<SslIssuanceWorkItem> _completedItems = new();
    private readonly Channel<SslIssuanceWorkItem> _channel = Channel.CreateUnbounded<SslIssuanceWorkItem>(
        new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    /// <inheritdoc />
    public ValueTask EnqueueAsync(SslIssuanceWorkItem item, CancellationToken cancellationToken)
    {
        return _channel.Writer.WriteAsync(item, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<SslIssuanceWorkItem> DequeueAsync(CancellationToken cancellationToken)
    {
        return _channel.Reader.ReadAsync(cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask CompleteAsync(SslIssuanceWorkItem item, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _completedItems.Enqueue(item);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask DeadLetterAsync(SslIssuanceDeadLetterItem item, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _deadLetters.Enqueue(item);
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Lay mot dead-letter item de test/diagnostic noi bo ma khong expose secret.
    /// </summary>
    /// <param name="item">Dead-letter item neu co.</param>
    /// <returns>True neu lay duoc mot item.</returns>
    public bool TryDequeueDeadLetter(out SslIssuanceDeadLetterItem? item)
    {
        return _deadLetters.TryDequeue(out item);
    }

    /// <summary>
    /// Snapshot cac item da complete de unit test worker boundary trong process.
    /// </summary>
    public IReadOnlyList<SslIssuanceWorkItem> CompletedItems => _completedItems.ToArray();
}
