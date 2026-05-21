using TenantService.Infrastructure.Ssl;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho cau hinh provider tao certificate material.
/// </summary>
public sealed class SslCertificateIssuerOptionsTests
{
    [Fact]
    public void Defaults_KeepIssuerDisabled()
    {
        var options = new SslCertificateIssuerOptions();

        Assert.Equal("SslCertificateIssuer", SslCertificateIssuerOptions.SectionName);
        Assert.Equal(SslCertificateIssuerOptions.DisabledProvider, options.Provider);
        Assert.True(options.IsDisabledProvider);
        Assert.False(options.IsFileSystemPemProvider);
        Assert.False(options.IsAcmeHttp01Provider);
        Assert.True(options.IsSupportedProvider);
    }

    [Fact]
    public void FileSystemPemProvider_RequiresRootedCertificateAndKeyTemplates()
    {
        var options = new SslCertificateIssuerOptions
        {
            Provider = SslCertificateIssuerOptions.FileSystemPemProvider,
            CertificatePathTemplate = "relative/cert.pem",
            KeyPathTemplate = "relative/key.pem"
        };

        Assert.True(options.IsFileSystemPemProvider);
        Assert.True(options.IsSupportedProvider);
        Assert.False(options.HasValidFileSystemPemTemplates);
    }

    [Fact]
    public void FileSystemPemProvider_AcceptsRootedCertificateAndKeyTemplates()
    {
        var root = Path.GetPathRoot(Path.GetTempPath())!;
        var options = new SslCertificateIssuerOptions
        {
            Provider = SslCertificateIssuerOptions.FileSystemPemProvider,
            CertificatePathTemplate = Path.Combine(root, "certs", "{tenantId:N}", "{domainId:N}", "cert.pem"),
            KeyPathTemplate = Path.Combine(root, "certs", "{tenantId:N}", "{domainId:N}", "key.pem"),
            ChainPathTemplate = Path.Combine(root, "certs", "{tenantId:N}", "{domainId:N}", "chain.pem")
        };

        Assert.True(options.HasValidFileSystemPemTemplates);
    }

    [Fact]
    public void AcmeHttp01Provider_RequiresRuntimeAccountAndChallengeConfig()
    {
        var options = new SslCertificateIssuerOptions
        {
            Provider = SslCertificateIssuerOptions.AcmeHttp01Provider,
            AcmeDirectoryUrl = "not-a-uri",
            AcmeAccountEmail = "",
            AcmeAccountKeyPath = "relative/account.pem",
            AcmeHttpChallengeRootPath = "relative/wwwroot"
        };

        Assert.True(options.IsAcmeHttp01Provider);
        Assert.True(options.IsSupportedProvider);
        Assert.False(options.HasValidAcmeHttp01Config);
    }

    [Fact]
    public void AcmeHttp01Provider_AcceptsSafeRuntimeConfig()
    {
        var root = Path.GetPathRoot(Path.GetTempPath())!;
        var options = new SslCertificateIssuerOptions
        {
            Provider = SslCertificateIssuerOptions.AcmeHttp01Provider,
            AcmeDirectoryUrl = "https://acme-staging-v02.api.letsencrypt.org/directory",
            AcmeAccountEmail = "ops@example.test",
            AcmeAccountKeyPath = Path.Combine(root, "runtime", "acme", "account-key.pem"),
            AcmeHttpChallengeRootPath = Path.Combine(root, "runtime", "acme-challenges")
        };

        Assert.True(options.IsAcmeHttp01Provider);
        Assert.True(options.HasValidAcmeHttp01Config);
    }
}
