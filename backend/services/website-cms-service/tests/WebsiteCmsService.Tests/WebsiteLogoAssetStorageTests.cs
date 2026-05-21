using System.Security.Cryptography;
using WebsiteCmsService.Application.Website;
using WebsiteCmsService.Infrastructure.Assets;
using Xunit;

namespace WebsiteCmsService.Tests;

/// <summary>
/// Unit test cho filesystem storage lưu logo public theo tenant của Website CMS.
/// </summary>
public sealed class WebsiteLogoAssetStorageTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<SET_ASSET_ROOT>")]
    [InlineData("${WEBSITE_ASSET_ROOT}")]
    [InlineData("relative/assets")]
    public void ResolveAssetRoot_RejectsUnsafePath(string assetRootPath)
    {
        var options = new WebsiteLogoAssetStorageOptions { AssetRootPath = assetRootPath };

        var error = Assert.Throws<InvalidOperationException>(() => options.ResolveAssetRootDirectory());

        Assert.Contains("WebsiteCms:Assets:AssetRootPath", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StoreLogoAsync_WritesTenantScopedFileAndReturnsPublicLogoUrl()
    {
        var tenantId = Guid.Parse("aaaaaaaa-1111-4222-8333-bbbbbbbbbbbb");
        var root = Path.Combine(Path.GetTempPath(), $"clinic-saas-logo-assets-{Guid.NewGuid():N}");
        var options = new WebsiteLogoAssetStorageOptions
        {
            AssetRootPath = root,
            PublicBasePath = "/assets/tenants",
            MaxLogoBytes = 1024
        };
        var storage = new FileSystemWebsiteLogoAssetStorage(options);
        var content = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/p9sAAAAASUVORK5CYII=");

        var result = await storage.StoreLogoAsync(
            new WebsiteLogoAssetUpload(
                tenantId,
                "clinic logo.png",
                "image/png",
                content.LongLength,
                new MemoryStream(content)),
            CancellationToken.None);

        var expectedHash = Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();
        var expectedPath = Path.Combine(root, tenantId.ToString("D"), "logos", result.StoredFileName);

        Assert.Equal($"/assets/tenants/{tenantId:D}/logos/{result.StoredFileName}", result.LogoUrl);
        Assert.Equal("image/png", result.ContentType);
        Assert.Equal(content.LongLength, result.SizeBytes);
        Assert.Equal(expectedHash, result.Sha256);
        Assert.True(File.Exists(expectedPath));
        Assert.Equal(content, await File.ReadAllBytesAsync(expectedPath));
    }

    [Fact]
    public async Task StoreLogoAsync_OversizedFile_RejectsBeforeWriting()
    {
        var tenantId = Guid.NewGuid();
        var root = Path.Combine(Path.GetTempPath(), $"clinic-saas-logo-assets-{Guid.NewGuid():N}");
        var storage = new FileSystemWebsiteLogoAssetStorage(new WebsiteLogoAssetStorageOptions
        {
            AssetRootPath = root,
            MaxLogoBytes = 2
        });

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => storage.StoreLogoAsync(
            new WebsiteLogoAssetUpload(
                tenantId,
                "logo.png",
                "image/png",
                3,
                new MemoryStream([1, 2, 3])),
            CancellationToken.None));

        Assert.Contains("maximum size", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(Directory.Exists(Path.Combine(root, tenantId.ToString("D"))));
    }

    [Fact]
    public async Task StoreLogoAsync_UnsupportedContentType_RejectsUpload()
    {
        var storage = new FileSystemWebsiteLogoAssetStorage(new WebsiteLogoAssetStorageOptions
        {
            AssetRootPath = Path.Combine(Path.GetTempPath(), $"clinic-saas-logo-assets-{Guid.NewGuid():N}")
        });

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => storage.StoreLogoAsync(
            new WebsiteLogoAssetUpload(
                Guid.NewGuid(),
                "logo.png",
                "text/plain",
                3,
                new MemoryStream([1, 2, 3])),
            CancellationToken.None));

        Assert.Contains("content type", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task OpenLogoAsync_RejectsPathTraversal()
    {
        var root = Path.Combine(Path.GetTempPath(), $"clinic-saas-logo-assets-{Guid.NewGuid():N}");
        var storage = new FileSystemWebsiteLogoAssetStorage(new WebsiteLogoAssetStorageOptions
        {
            AssetRootPath = root
        });

        var result = await storage.OpenLogoAsync(Guid.NewGuid(), "../secret.png", CancellationToken.None);

        Assert.Null(result);
    }
}
