using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Regression tests cho SQL shape cua DapperTenantRepository khi schema domain thay doi.
/// </summary>
public sealed class DapperTenantRepositorySqlShapeTests
{
    [Fact]
    public void CreateTenantDomainInsert_IncludesRequiredDnsSslColumns()
    {
        var source = File.ReadAllText(FindRepositorySource());
        var insertStart = source.IndexOf(
            "insert into platform.tenant_domains (",
            StringComparison.Ordinal);
        var insertEnd = source.IndexOf(
            "tenant.Domains.Select",
            insertStart,
            StringComparison.Ordinal);

        Assert.True(insertStart >= 0);
        Assert.True(insertEnd > insertStart);

        var insertBlock = source[insertStart..insertEnd];
        Assert.Contains("dns_status", insertBlock);
        Assert.Contains("dns_records", insertBlock);
        Assert.Contains("last_checked_at_utc", insertBlock);
        Assert.Contains("retry_count", insertBlock);
        Assert.Contains("ssl_status", insertBlock);
        Assert.Contains("status_message", insertBlock);
    }

    [Fact]
    public void RetryDnsAsync_UpdatesRetryStateAndDnsRecordSnapshot()
    {
        var source = File.ReadAllText(FindDomainOperationsRepositorySource());
        var updateStart = source.IndexOf(
            "update platform.tenant_domains d",
            StringComparison.Ordinal);
        var updateEnd = source.IndexOf(
            "returning",
            updateStart,
            StringComparison.Ordinal);

        Assert.True(updateStart >= 0);
        Assert.True(updateEnd > updateStart);

        var updateBlock = source[updateStart..updateEnd];
        Assert.Contains("retry_count = d.retry_count + 1", updateBlock);
        Assert.Contains("last_checked_at_utc = @Now", updateBlock);
        Assert.Contains("next_retry_at_utc = @NextRetryAt", updateBlock);
        Assert.Contains("dns_status = @DnsStatus", updateBlock);
        Assert.Contains("status_message = @StatusMessage", updateBlock);
        Assert.Contains("dns_records = @DnsRecords::jsonb", updateBlock);
        Assert.DoesNotContain("dns_records = coalesce(d.dns_records", updateBlock);
    }

    [Fact]
    public void RequestSslIssuanceAsync_UpdatesOnlySafeSslMetadata()
    {
        var source = File.ReadAllText(FindDomainOperationsRepositorySource());
        var methodStart = source.IndexOf(
            "RequestSslIssuanceAsync(",
            StringComparison.Ordinal);
        var updateStart = source.IndexOf(
            "update platform.tenant_domains d",
            methodStart,
            StringComparison.Ordinal);
        var updateEnd = source.IndexOf(
            "returning",
            updateStart,
            StringComparison.Ordinal);

        Assert.True(methodStart >= 0);
        Assert.True(updateStart > methodStart);
        Assert.True(updateEnd > updateStart);

        var updateBlock = source[updateStart..updateEnd];
        Assert.Contains("ssl_status = @SslStatus", updateBlock);
        Assert.Contains("ssl_issuer = null", updateBlock);
        Assert.Contains("expires_at_utc = null", updateBlock);
        Assert.Contains("ssl_certificate_ref = null", updateBlock);
        Assert.Contains("ssl_fingerprint_sha256 = null", updateBlock);
        Assert.Contains("ssl_not_before_utc = null", updateBlock);
        Assert.Contains("ssl_renewal_due_at_utc = null", updateBlock);
        Assert.Contains("status_message = @StatusMessage", updateBlock);
        Assert.Contains("and d.dns_status = 'verified'", updateBlock);
        Assert.DoesNotContain("certificate_pem", updateBlock, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("certificate_body", updateBlock, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pem", updateBlock, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("private_key", updateBlock, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CompleteSslIssuanceAsync_UpdatesOnlyIssuedOrFailedMetadata()
    {
        var source = File.ReadAllText(FindDomainOperationsRepositorySource());
        var methodStart = source.IndexOf(
            "CompleteSslIssuanceAsync(",
            StringComparison.Ordinal);
        var updateStart = source.IndexOf(
            "update platform.tenant_domains d",
            methodStart,
            StringComparison.Ordinal);
        var updateEnd = source.IndexOf(
            "returning",
            updateStart,
            StringComparison.Ordinal);

        Assert.True(methodStart >= 0);
        Assert.True(updateStart > methodStart);
        Assert.True(updateEnd > updateStart);

        var updateBlock = source[updateStart..updateEnd];
        Assert.Contains("ssl_status = @SslStatus", updateBlock);
        Assert.Contains("ssl_issuer = @SslIssuer", updateBlock);
        Assert.Contains("expires_at_utc = @ExpiresAt", updateBlock);
        Assert.Contains("ssl_certificate_ref = @CertificateReference", updateBlock);
        Assert.Contains("ssl_fingerprint_sha256 = @FingerprintSha256", updateBlock);
        Assert.Contains("ssl_not_before_utc = @NotBefore", updateBlock);
        Assert.Contains("ssl_renewal_due_at_utc = @RenewalDueAt", updateBlock);
        Assert.Contains("status_message = @StatusMessage", updateBlock);
        Assert.Contains("and d.ssl_status = 'pending'", updateBlock);
        Assert.DoesNotContain("certificate_pem", updateBlock, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("certificate_body", updateBlock, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pem", updateBlock, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("private_key", updateBlock, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ResolvePublicDomainAsync_SelectsDomainTypeForPublicPolicy()
    {
        var source = File.ReadAllText(FindDomainOperationsRepositorySource());
        var methodStart = source.IndexOf(
            "ResolvePublicDomainAsync(",
            StringComparison.Ordinal);
        var selectStart = source.IndexOf(
            "select",
            methodStart,
            StringComparison.Ordinal);
        var selectEnd = source.IndexOf(
            "from platform.tenant_domains d",
            selectStart,
            StringComparison.Ordinal);

        Assert.True(methodStart >= 0);
        Assert.True(selectStart > methodStart);
        Assert.True(selectEnd > selectStart);

        var selectBlock = source[selectStart..selectEnd];
        Assert.Contains("d.domain_type", selectBlock);
    }

    [Fact]
    public void SslCertificateReferenceMigration_AddsOnlyOpaqueReferenceMetadata()
    {
        var source = File.ReadAllText(FindMigrationSource("0005_add_ssl_certificate_reference_metadata.sql"));

        Assert.Contains("ssl_certificate_ref", source);
        Assert.Contains("ssl_fingerprint_sha256", source);
        Assert.Contains("ssl_not_before_utc", source);
        Assert.Contains("ssl_renewal_due_at_utc", source);
        Assert.DoesNotContain("certificate_pem", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("certificate_body", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("private_key", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pem_body", source, StringComparison.OrdinalIgnoreCase);
    }

    private static string FindRepositorySource()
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
                "Persistence",
                "DapperTenantRepository.cs");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("DapperTenantRepository.cs was not found from the test output path.");
    }

    private static string FindDomainOperationsRepositorySource()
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
                "Persistence",
                "DapperTenantDomainOperationsRepository.cs");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("DapperTenantDomainOperationsRepository.cs was not found from the test output path.");
    }

    private static string FindMigrationSource(string fileName)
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
                fileName);

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"{fileName} was not found from the test output path.");
    }
}
