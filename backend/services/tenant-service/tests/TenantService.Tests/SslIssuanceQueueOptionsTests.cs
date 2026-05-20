using TenantService.Infrastructure.Ssl;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho cau hinh retry/lease cua durable SSL issuance queue.
/// </summary>
public sealed class SslIssuanceQueueOptionsTests
{
    [Fact]
    public void Defaults_KeepSafeDurableQueuePolicy()
    {
        var options = new SslIssuanceQueueOptions();

        Assert.Equal("SslIssuanceQueue", SslIssuanceQueueOptions.SectionName);
        Assert.Equal(3, options.MaxAttempts);
        Assert.Equal(TimeSpan.FromSeconds(1), options.PollDelay);
        Assert.Equal(TimeSpan.FromSeconds(30), options.RetryDelay);
        Assert.Equal(TimeSpan.FromMinutes(15), options.ProcessingLease);
    }
}
