using TenantService.Infrastructure.Ssl;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho cấu hình certificate store trước khi bật ACME/provider thật.
/// </summary>
public sealed class SslCertificateStoreOptionsTests
{
    [Fact]
    public void Defaults_KeepCertificateStoreDisabledUntilProviderConfigured()
    {
        var options = new SslCertificateStoreOptions();

        Assert.Equal("SslCertificateStore", SslCertificateStoreOptions.SectionName);
        Assert.Equal("Disabled", SslCertificateStoreOptions.DisabledProvider);
        Assert.Equal("FileSystem", SslCertificateStoreOptions.FileSystemProvider);
        Assert.Equal("Disabled", options.Provider);
        Assert.Equal("tenant-domains/ssl", options.ReferencePrefix);
        Assert.True(options.IsDisabledProvider);
        Assert.False(options.IsFileSystemProvider);
        Assert.True(options.IsSupportedProvider);
    }

    [Fact]
    public void UnsupportedProvider_IsRejectedUntilStoreAdapterExists()
    {
        var options = new SslCertificateStoreOptions
        {
            Provider = "Vault"
        };

        Assert.False(options.IsDisabledProvider);
        Assert.False(options.IsSupportedProvider);
    }

    [Theory]
    [InlineData("")]
    [InlineData("tenant-domains/ssl")]
    public void FileSystemProvider_RequiresAbsoluteRootPath(string rootPath)
    {
        var options = new SslCertificateStoreOptions
        {
            Provider = SslCertificateStoreOptions.FileSystemProvider,
            RootPath = rootPath
        };

        Assert.True(options.IsFileSystemProvider);
        Assert.True(options.IsSupportedProvider);
        Assert.False(options.HasValidFileSystemRoot);
    }

    [Fact]
    public void FileSystemProvider_AcceptsAbsoluteRootPath()
    {
        var options = new SslCertificateStoreOptions
        {
            Provider = SslCertificateStoreOptions.FileSystemProvider,
            RootPath = Path.Combine(Path.GetTempPath(), "clinic-saas-test-certs")
        };

        Assert.True(options.IsFileSystemProvider);
        Assert.True(options.HasValidFileSystemRoot);
    }
}
