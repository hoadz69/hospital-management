using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TenantService.Application.Domains;
using TenantService.Infrastructure.Ssl;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho scheduler renew SSL dựa trên metadata `ssl_renewal_due_at_utc`.
/// </summary>
public sealed class SslRenewalSchedulerTests
{
    [Fact]
    public void Defaults_KeepRenewalSchedulerDisabledUntilRuntimeConfigured()
    {
        var options = new SslRenewalSchedulerOptions();

        Assert.Equal("SslRenewalScheduler", SslRenewalSchedulerOptions.SectionName);
        Assert.False(options.Enabled);
        Assert.Equal(TimeSpan.FromMinutes(15), options.PollDelay);
        Assert.Equal(25, options.BatchSize);
    }

    [Fact]
    public async Task RunOnceAsync_Disabled_DoesNotClaimRenewals()
    {
        var repository = new FakeSslRenewalRepository(
            [new SslIssuanceWorkItem(Guid.NewGuid(), Guid.NewGuid())]);
        var queue = new InMemorySslIssuanceQueue();
        var scheduler = new SslRenewalScheduler(
            repository,
            queue,
            Options.Create(new SslRenewalSchedulerOptions { Enabled = false }),
            TimeProvider.System,
            NullLogger<SslRenewalScheduler>.Instance);

        var count = await scheduler.RunOnceAsync(CancellationToken.None);

        Assert.Equal(0, count);
        Assert.Equal(0, repository.CallCount);
    }

    [Fact]
    public async Task RunOnceAsync_Enabled_ClaimsDueRenewalsAndEnqueuesWorkItems()
    {
        var tenantId = Guid.NewGuid();
        var domainId = Guid.NewGuid();
        var repository = new FakeSslRenewalRepository([new SslIssuanceWorkItem(tenantId, domainId)]);
        var queue = new InMemorySslIssuanceQueue();
        var now = new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero);
        var scheduler = new SslRenewalScheduler(
            repository,
            queue,
            Options.Create(new SslRenewalSchedulerOptions
            {
                Enabled = true,
                BatchSize = 10
            }),
            new FixedTimeProvider(now),
            NullLogger<SslRenewalScheduler>.Instance);

        var count = await scheduler.RunOnceAsync(CancellationToken.None);
        var queued = await queue.DequeueAsync(CancellationToken.None);

        Assert.Equal(1, count);
        Assert.Equal(now, repository.LastNow);
        Assert.Equal(10, repository.LastBatchSize);
        Assert.Equal(tenantId, queued.TenantId);
        Assert.Equal(domainId, queued.DomainId);
    }

    private sealed class FakeSslRenewalRepository : ISslRenewalRepository
    {
        private readonly IReadOnlyList<SslIssuanceWorkItem> _items;

        public FakeSslRenewalRepository(IReadOnlyList<SslIssuanceWorkItem> items)
        {
            _items = items;
        }

        public int CallCount { get; private set; }

        public DateTimeOffset? LastNow { get; private set; }

        public int? LastBatchSize { get; private set; }

        public Task<IReadOnlyList<SslIssuanceWorkItem>> ClaimDueSslRenewalsAsync(
            DateTimeOffset now,
            int batchSize,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastNow = now;
            LastBatchSize = batchSize;
            return Task.FromResult(_items);
        }
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
