using System.Text;
using TenantService.Infrastructure.Ssl;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho adapter certificate store dạng mounted file system.
/// </summary>
public sealed class FileSystemSslCertificateStoreTests : IDisposable
{
    private readonly string _rootPath = Path.Combine(
        Path.GetTempPath(),
        "clinic-saas-store-tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task StoreAsync_WritesMaterialUnderRootAndReturnsOpaqueReference()
    {
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var domainId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var options = new SslCertificateStoreOptions
        {
            Provider = SslCertificateStoreOptions.FileSystemProvider,
            ReferencePrefix = "tenant-domains/ssl",
            RootPath = _rootPath
        };
        var store = new FileSystemSslCertificateStore(options);

        var result = await store.StoreAsync(
            new SslCertificateStoreWriteRequest(
                tenantId,
                domainId,
                "demo.clinicos.local",
                Encoding.UTF8.GetBytes("certificate bytes"),
                Encoding.UTF8.GetBytes("key bytes"),
                Encoding.UTF8.GetBytes("chain bytes")),
            CancellationToken.None);

        Assert.Equal("tenant-domains/ssl/11111111111111111111111111111111/22222222222222222222222222222222/current", result.CertificateReference);
        Assert.DoesNotContain(_rootPath, result.CertificateReference, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(Path.Combine(_rootPath, "11111111111111111111111111111111", "22222222222222222222222222222222", "current", "cert.pem")));
        Assert.True(File.Exists(Path.Combine(_rootPath, "11111111111111111111111111111111", "22222222222222222222222222222222", "current", "key.pem")));
        Assert.True(File.Exists(Path.Combine(_rootPath, "11111111111111111111111111111111", "22222222222222222222222222222222", "current", "chain.pem")));
    }

    public void Dispose()
    {
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }
}
