using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Domains;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TenantService.Application.Domains;
using TenantService.Infrastructure.Ssl;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho queue/worker SSL issuance, dam bao HTTP handler khong chay provider truc tiep.
/// </summary>
public sealed class SslIssuanceWorkerTests
{
    [Fact]
    public async Task InMemorySslIssuanceQueue_EnqueueThenDequeue_ReturnsTenantAndDomainIds()
    {
        var queue = new InMemorySslIssuanceQueue();
        var tenantId = Guid.NewGuid();
        var domainId = Guid.NewGuid();

        await queue.EnqueueAsync(new SslIssuanceWorkItem(tenantId, domainId), CancellationToken.None);
        var item = await queue.DequeueAsync(CancellationToken.None);

        Assert.Equal(tenantId, item.TenantId);
        Assert.Equal(domainId, item.DomainId);
    }

    [Fact]
    public async Task SslIssuanceBackgroundWorker_ProcessOneAsync_UsesScopedHandler()
    {
        var tenantId = Guid.NewGuid();
        var domainId = Guid.NewGuid();
        var queue = new InMemorySslIssuanceQueue();
        var repository = new FakeTenantDomainOperationsRepository(tenantId, domainId);
        var issuer = new FakeSslCertificateIssuer("issued", "test-acme", DateTimeOffset.UtcNow.AddDays(90));
        var services = new ServiceCollection();
        services.AddSingleton<ISslIssuanceQueue>(queue);
        services.AddScoped<ITenantDomainOperationsRepository>(_ => repository);
        services.AddScoped<IDnsVerificationProvider>(_ => PendingDnsVerificationProvider.Instance);
        services.AddScoped<ISslCertificateIssuer>(_ => issuer);
        services.AddScoped<TenantDomainOperationsHandler>();
        await using var provider = services.BuildServiceProvider();
        var worker = new SslIssuanceBackgroundWorker(
            queue,
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<SslIssuanceBackgroundWorker>.Instance);

        await queue.EnqueueAsync(new SslIssuanceWorkItem(tenantId, domainId), CancellationToken.None);
        var processed = await worker.ProcessOneAsync(CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(1, issuer.CallCount);
        Assert.Equal("issued", repository.LastIssuedStatus);
        Assert.Equal("test-acme", repository.LastIssuedIssuer);
        var completed = Assert.Single(queue.CompletedItems);
        Assert.Equal(tenantId, completed.TenantId);
        Assert.Equal(domainId, completed.DomainId);
    }

    [Fact]
    public async Task SslIssuanceBackgroundWorker_ProcessOneAsync_RequeuesTransientFailureWithNextAttempt()
    {
        var tenantId = Guid.NewGuid();
        var domainId = Guid.NewGuid();
        var queue = new InMemorySslIssuanceQueue();
        var repository = new FakeTenantDomainOperationsRepository(tenantId, domainId)
        {
            ThrowOnGetDomain = true
        };
        var services = new ServiceCollection();
        services.AddSingleton<ISslIssuanceQueue>(queue);
        services.AddScoped<ITenantDomainOperationsRepository>(_ => repository);
        services.AddScoped<IDnsVerificationProvider>(_ => PendingDnsVerificationProvider.Instance);
        services.AddScoped<ISslCertificateIssuer>(_ => new FakeSslCertificateIssuer("issued", "test-acme", DateTimeOffset.UtcNow.AddDays(90)));
        services.AddScoped<TenantDomainOperationsHandler>();
        await using var provider = services.BuildServiceProvider();
        var worker = new SslIssuanceBackgroundWorker(
            queue,
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<SslIssuanceBackgroundWorker>.Instance);

        await queue.EnqueueAsync(new SslIssuanceWorkItem(tenantId, domainId), CancellationToken.None);
        var processed = await worker.ProcessOneAsync(CancellationToken.None);
        var retried = await queue.DequeueAsync(CancellationToken.None);

        Assert.False(processed);
        Assert.Equal(tenantId, retried.TenantId);
        Assert.Equal(domainId, retried.DomainId);
        Assert.Equal(2, retried.Attempt);
        Assert.False(queue.TryDequeueDeadLetter(out _));
    }

    [Fact]
    public async Task SslIssuanceBackgroundWorker_ProcessOneAsync_DeadLettersAfterMaxAttempts()
    {
        var tenantId = Guid.NewGuid();
        var domainId = Guid.NewGuid();
        var queue = new InMemorySslIssuanceQueue();
        var repository = new FakeTenantDomainOperationsRepository(tenantId, domainId)
        {
            ThrowOnGetDomain = true
        };
        var services = new ServiceCollection();
        services.AddSingleton<ISslIssuanceQueue>(queue);
        services.AddScoped<ITenantDomainOperationsRepository>(_ => repository);
        services.AddScoped<IDnsVerificationProvider>(_ => PendingDnsVerificationProvider.Instance);
        services.AddScoped<ISslCertificateIssuer>(_ => new FakeSslCertificateIssuer("issued", "test-acme", DateTimeOffset.UtcNow.AddDays(90)));
        services.AddScoped<TenantDomainOperationsHandler>();
        await using var provider = services.BuildServiceProvider();
        var worker = new SslIssuanceBackgroundWorker(
            queue,
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<SslIssuanceBackgroundWorker>.Instance);

        await queue.EnqueueAsync(new SslIssuanceWorkItem(tenantId, domainId, 3), CancellationToken.None);
        var processed = await worker.ProcessOneAsync(CancellationToken.None);
        var hasDeadLetter = queue.TryDequeueDeadLetter(out var deadLetter);

        Assert.False(processed);
        Assert.True(hasDeadLetter);
        Assert.Equal(tenantId, deadLetter!.TenantId);
        Assert.Equal(domainId, deadLetter.DomainId);
        Assert.Equal(3, deadLetter.Attempt);
        Assert.Equal("InvalidOperationException", deadLetter.Reason);
    }

    [Fact]
    public void TenantDomainOperationsEndpoints_SslRequestEnqueuesWithoutTaskRun()
    {
        var source = File.ReadAllText(FindEndpointSource());

        Assert.Contains("ISslIssuanceQueue", source);
        Assert.Contains("EnqueueAsync", source);
        Assert.DoesNotContain("Task.Run", source, StringComparison.Ordinal);
    }

    private static string FindEndpointSource()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "backend",
                "services",
                "tenant-service",
                "src",
                "TenantService.Api",
                "Endpoints",
                "TenantDomainOperationsEndpoints.cs");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("TenantDomainOperationsEndpoints.cs was not found from the test output path.");
    }

    private sealed class FakeTenantDomainOperationsRepository : ITenantDomainOperationsRepository
    {
        private readonly Guid _tenantId;
        private readonly Guid _domainId;

        public FakeTenantDomainOperationsRepository(Guid tenantId, Guid domainId)
        {
            _tenantId = tenantId;
            _domainId = domainId;
        }

        public string? LastIssuedStatus { get; private set; }

        public string? LastIssuedIssuer { get; private set; }

        public bool ThrowOnGetDomain { get; init; }

        public Task<bool> TenantExistsAsync(Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult(tenantId == _tenantId);

        public Task<IReadOnlyList<DomainDnsSslStateResponse>> ListDomainsAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<DomainDnsSslStateResponse>>([]);

        public Task<DomainDnsSslStateResponse?> GetDomainAsync(
            Guid tenantId,
            Guid domainId,
            CancellationToken cancellationToken)
        {
            if (ThrowOnGetDomain)
            {
                throw new InvalidOperationException("Transient repository failure.");
            }

            return Task.FromResult<DomainDnsSslStateResponse?>(
                tenantId == _tenantId && domainId == _domainId
                    ? BuildResponse("verified", "pending")
                    : null);
        }

        public Task<DomainDnsSslStateResponse?> RetryDnsAsync(
            Guid tenantId,
            Guid domainId,
            DateTimeOffset now,
            DateTimeOffset nextRetryAt,
            string dnsStatus,
            IReadOnlyList<DomainDnsRecordResponse> dnsRecords,
            string statusMessage,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Worker test does not retry DNS.");

        public Task<DomainDnsSslStateResponse?> RequestSslIssuanceAsync(
            Guid tenantId,
            Guid domainId,
            DateTimeOffset requestedAt,
            string sslStatus,
            string statusMessage,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Worker test does not request SSL from HTTP path.");

        public Task<DomainDnsSslStateResponse?> CompleteSslIssuanceAsync(
            Guid tenantId,
            Guid domainId,
            string sslStatus,
            string? sslIssuer,
            DateTimeOffset? expiresAt,
            string? certificateReference,
            string? fingerprintSha256,
            DateTimeOffset? notBefore,
            DateTimeOffset? renewalDueAt,
            string statusMessage,
            CancellationToken cancellationToken)
        {
            LastIssuedStatus = sslStatus;
            LastIssuedIssuer = sslIssuer;

            return Task.FromResult<DomainDnsSslStateResponse?>(
                tenantId == _tenantId && domainId == _domainId
                    ? BuildResponse("verified", sslStatus, sslIssuer, expiresAt, statusMessage)
                    : null);
        }

        public Task<Result<DomainResponse>> RegisterDomainAsync(
            Guid tenantId,
            RegisterDomainRequest request,
            DateTimeOffset now,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Worker test does not register domains.");

        public Task<DomainPublishResponse?> PublishAsync(
            Guid tenantId,
            DateTimeOffset now,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Worker test does not publish.");

        public Task<PublicDomainResolution?> ResolvePublicDomainAsync(
            string normalizedDomainName,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Worker test does not resolve public domains.");

        private DomainDnsSslStateResponse BuildResponse(
            string dnsStatus,
            string sslStatus,
            string? sslIssuer = null,
            DateTimeOffset? expiresAt = null,
            string? message = null)
            => new(
                _domainId,
                "demo.clinicos.local",
                dnsStatus,
                [new DomainDnsRecordResponse(
                    "CNAME",
                    "demo.clinicos.local",
                    "cname.clinicos.local",
                    "cname.clinicos.local",
                    "verified",
                    "CNAME matched provider lookup.")],
                DateTimeOffset.UtcNow,
                0,
                null,
                true,
                sslStatus,
                sslIssuer,
                expiresAt,
                message ?? "SSL test state.");
    }

    private sealed class FakeSslCertificateIssuer : ISslCertificateIssuer
    {
        private readonly SslCertificateIssuanceResult _result;

        public FakeSslCertificateIssuer(string sslStatus, string? sslIssuer, DateTimeOffset? expiresAt)
        {
            _result = new SslCertificateIssuanceResult(
                sslStatus,
                sslIssuer,
                expiresAt,
                "SSL certificate issued and stored by provider boundary.",
                "vault://tenant-domain-certificates/worker-test",
                "AABBCCDDEEFF00112233445566778899AABBCCDDEEFF00112233445566778899",
                DateTimeOffset.UtcNow.AddMinutes(-5),
                expiresAt?.AddDays(-14));
        }

        public int CallCount { get; private set; }

        public Task<SslCertificateIssuanceResult> IssueAsync(
            SslCertificateIssuanceRequest request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(_result);
        }
    }
}
