using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Regression tests cho schema va SQL durable queue SSL issuance.
/// </summary>
public sealed class SslIssuanceDurableQueueSqlShapeTests
{
    [Fact]
    public void Migration_CreatesTenantScopedSslIssuanceJobsWithSafeMetadata()
    {
        var migration = File.ReadAllText(FindMigrationSource());

        Assert.Contains("create table if not exists platform.ssl_issuance_jobs", migration, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tenant_id uuid not null", migration, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("domain_id uuid not null", migration, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("attempt integer not null default 1", migration, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status text not null", migration, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("last_error_code text null", migration, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("foreign key (tenant_id)", migration, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("foreign key (domain_id)", migration, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ix_ssl_issuance_jobs_processing_updated", migration, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("certificate_body", migration, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("private_key", migration, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DapperQueue_DequeueClaimsNextReadyJobWithSkipLocked()
    {
        var source = File.ReadAllText(FindDapperQueueSource());

        Assert.Contains("class DapperSslIssuanceQueue", source, StringComparison.Ordinal);
        Assert.Contains("for update skip locked", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status = 'processing'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status = 'queued'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("available_at_utc <= @Now", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("certificate_body", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("private_key", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DapperQueue_EnqueueRetryReschedulesProcessingJobInsteadOfNoOp()
    {
        var source = File.ReadAllText(FindDapperQueueSource());

        Assert.Contains("_options.RetryDelay", source, StringComparison.Ordinal);
        Assert.Contains("status = 'queued'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("available_at_utc = @AvailableAt", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("where tenant_id = @TenantId", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("and domain_id = @DomainId", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("and status = 'processing'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("and @Attempt > 1", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DapperQueue_DequeueRecoversStaleProcessingJobsBeforeClaimingNextJob()
    {
        var source = File.ReadAllText(FindDapperQueueSource());

        Assert.Contains("_options.ProcessingLease", source, StringComparison.Ordinal);
        Assert.Contains("processing_stale", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("updated_at_utc <= @StaleBefore", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("attempt < @MaxAttempts", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("attempt >= @MaxAttempts", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("MaxAttempts = _options.MaxAttempts", source, StringComparison.Ordinal);
        Assert.Contains("status = 'dead_letter'", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DependencyInjection_UsesDurableSslIssuanceQueueForRuntime()
    {
        var source = File.ReadAllText(FindDependencyInjectionSource());

        Assert.Contains("DapperSslIssuanceQueue", source, StringComparison.Ordinal);
        Assert.Contains("AddSingleton<ISslIssuanceQueue, DapperSslIssuanceQueue>", source, StringComparison.Ordinal);
        Assert.DoesNotContain("AddSingleton<ISslIssuanceQueue>(provider => provider.GetRequiredService<InMemorySslIssuanceQueue>())", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DependencyInjection_BindsSslIssuanceQueueOptions()
    {
        var source = File.ReadAllText(FindDependencyInjectionSource());

        Assert.Contains("AddOptions<SslIssuanceQueueOptions>()", source, StringComparison.Ordinal);
        Assert.Contains("SslIssuanceQueueOptions.SectionName", source, StringComparison.Ordinal);
        Assert.Contains("ValidateOnStart", source, StringComparison.Ordinal);
    }

    private static string FindMigrationSource()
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
                "TenantService.Infrastructure",
                "Migrations",
                "0004_create_ssl_issuance_jobs.sql");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("0004_create_ssl_issuance_jobs.sql was not found from the test output path.");
    }

    private static string FindDapperQueueSource()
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
                "TenantService.Infrastructure",
                "Ssl",
                "DapperSslIssuanceQueue.cs");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("DapperSslIssuanceQueue.cs was not found from the test output path.");
    }

    private static string FindDependencyInjectionSource()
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
                "TenantService.Infrastructure",
                "DependencyInjection.cs");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("DependencyInjection.cs was not found from the test output path.");
    }
}
