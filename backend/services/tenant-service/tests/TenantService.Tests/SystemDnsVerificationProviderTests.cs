using ClinicSaaS.Contracts.Domains;
using TenantService.Application.Domains;
using TenantService.Infrastructure.Dns;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho DNS verification adapter that khong can goi network that.
/// </summary>
public sealed class SystemDnsVerificationProviderTests
{
    [Fact]
    public async Task VerifyAsync_CnameMatchesExpectedTarget_ReturnsVerifiedSnapshot()
    {
        var lookup = new FakeDnsLookupClient(new DnsLookupResult(
            "cname.clinicos.local",
            ["edge.clinicos.local"]));
        var provider = new SystemDnsVerificationProvider(lookup);

        var result = await provider.VerifyAsync(
            BuildRequest("pending"),
            CancellationToken.None);

        Assert.Equal("verified", result.DnsStatus);
        Assert.Equal("DNS verified by provider lookup.", result.StatusMessage);
        var record = Assert.Single(result.DnsRecords);
        Assert.Equal("verified", record.Status);
        Assert.Equal("cname.clinicos.local", record.ActualValue);
        Assert.Equal("demo.clinicos.local", lookup.LastHost);
    }

    [Fact]
    public async Task VerifyAsync_LookupFails_ReturnsFailedSnapshotWithoutThrowing()
    {
        var lookup = new FakeDnsLookupClient(new InvalidOperationException("resolver offline"));
        var provider = new SystemDnsVerificationProvider(lookup);

        var result = await provider.VerifyAsync(
            BuildRequest("propagating"),
            CancellationToken.None);

        Assert.Equal("failed", result.DnsStatus);
        Assert.Equal("DNS provider lookup failed safely.", result.StatusMessage);
        var record = Assert.Single(result.DnsRecords);
        Assert.Equal("failed", record.Status);
        Assert.Null(record.ActualValue);
    }

    private static DnsVerificationRequest BuildRequest(string status)
        => new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "demo.clinicos.local",
            status,
            [new DomainDnsRecordResponse(
                "CNAME",
                "demo.clinicos.local",
                "cname.clinicos.local",
                null,
                status,
                "CNAME should point to the Clinic SaaS gateway.")]);

    private sealed class FakeDnsLookupClient : IDnsLookupClient
    {
        private readonly DnsLookupResult? _result;
        private readonly Exception? _exception;

        public FakeDnsLookupClient(DnsLookupResult result)
        {
            _result = result;
        }

        public FakeDnsLookupClient(Exception exception)
        {
            _exception = exception;
        }

        public string? LastHost { get; private set; }

        public Task<DnsLookupResult> LookupAsync(string host, CancellationToken cancellationToken)
        {
            LastHost = host;

            if (_exception is not null)
            {
                throw _exception;
            }

            return Task.FromResult(_result!);
        }
    }
}
