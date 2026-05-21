using System.Security.Cryptography;
using ClinicSaaS.Contracts.WebsiteCms;
using Microsoft.Extensions.Options;
using WebsiteCmsService.Application.Website;

namespace WebsiteCmsService.Infrastructure.Assets;

/// <summary>
/// Filesystem storage lưu logo Website CMS dưới thư mục tenant-scoped.
/// </summary>
public sealed class FileSystemWebsiteLogoAssetStorage : IWebsiteLogoAssetStorage
{
    private static readonly IReadOnlyDictionary<string, string> ContentTypesByExtension =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".webp"] = "image/webp"
        };

    private readonly WebsiteLogoAssetStorageOptions _options;

    /// <summary>
    /// Khởi tạo storage từ options đã bind qua DI.
    /// </summary>
    /// <param name="options">Options filesystem asset storage.</param>
    public FileSystemWebsiteLogoAssetStorage(IOptions<WebsiteLogoAssetStorageOptions> options)
        : this(options.Value)
    {
    }

    /// <summary>
    /// Khởi tạo storage trực tiếp cho unit test hoặc cấu hình thủ công.
    /// </summary>
    /// <param name="options">Options filesystem asset storage.</param>
    public FileSystemWebsiteLogoAssetStorage(WebsiteLogoAssetStorageOptions options)
    {
        _options = options;
    }

    /// <inheritdoc />
    public async Task<WebsiteLogoAssetResponse> StoreLogoAsync(
        WebsiteLogoAssetUpload upload,
        CancellationToken cancellationToken)
    {
        ValidateUpload(upload);
        if (upload.SizeBytes > _options.MaxLogoBytes)
        {
            throw new InvalidOperationException("Logo file exceeds the configured maximum size.");
        }

        var root = _options.ResolveAssetRootDirectory();
        var extension = Path.GetExtension(upload.OriginalFileName).ToLowerInvariant();
        var contentType = NormalizeContentType(upload.ContentType);
        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var logoDirectory = GetTenantLogoDirectory(root, upload.TenantId);
        Directory.CreateDirectory(logoDirectory);
        var fullPath = Path.Combine(logoDirectory, storedFileName);

        var sha256 = await WriteAndHashAsync(upload.Content, fullPath, upload.SizeBytes, cancellationToken);
        return new WebsiteLogoAssetResponse(
            upload.TenantId,
            storedFileName,
            BuildLogoUrl(upload.TenantId, storedFileName),
            contentType,
            upload.SizeBytes,
            sha256);
    }

    /// <inheritdoc />
    public Task<WebsiteLogoAssetReadResult?> OpenLogoAsync(
        Guid tenantId,
        string storedFileName,
        CancellationToken cancellationToken)
    {
        if (!IsSafeFileName(storedFileName))
        {
            return Task.FromResult<WebsiteLogoAssetReadResult?>(null);
        }

        var extension = Path.GetExtension(storedFileName);
        if (!ContentTypesByExtension.TryGetValue(extension, out var contentType))
        {
            return Task.FromResult<WebsiteLogoAssetReadResult?>(null);
        }

        var root = _options.ResolveAssetRootDirectory();
        var logoDirectory = GetTenantLogoDirectory(root, tenantId);
        var fullPath = Path.GetFullPath(Path.Combine(logoDirectory, storedFileName));
        var normalizedLogoDirectory = Path.GetFullPath(logoDirectory);
        if (!fullPath.StartsWith(normalizedLogoDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || !File.Exists(fullPath))
        {
            return Task.FromResult<WebsiteLogoAssetReadResult?>(null);
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult<WebsiteLogoAssetReadResult?>(new WebsiteLogoAssetReadResult(contentType, stream));
    }

    private static void ValidateUpload(WebsiteLogoAssetUpload upload)
    {
        if (upload.TenantId == Guid.Empty)
        {
            throw new InvalidOperationException("Tenant id must be a non-empty GUID.");
        }

        if (upload.Content is null || !upload.Content.CanRead)
        {
            throw new InvalidOperationException("Logo file content must be readable.");
        }

        if (upload.SizeBytes <= 0)
        {
            throw new InvalidOperationException("Logo file must not be empty.");
        }

        if (!IsSafeFileName(upload.OriginalFileName))
        {
            throw new InvalidOperationException("Logo file name must be a safe file name.");
        }

        var extension = Path.GetExtension(upload.OriginalFileName);
        if (!ContentTypesByExtension.TryGetValue(extension, out var expectedContentType))
        {
            throw new InvalidOperationException("Logo file extension is not supported.");
        }

        var contentType = NormalizeContentType(upload.ContentType);
        if (!string.Equals(contentType, expectedContentType, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Logo file content type is not supported.");
        }
    }

    private static async Task<string> WriteAndHashAsync(
        Stream content,
        string fullPath,
        long expectedSizeBytes,
        CancellationToken cancellationToken)
    {
        using var sha256 = SHA256.Create();
        await using var target = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        var buffer = new byte[81920];
        long total = 0;

        while (true)
        {
            var read = await content.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
            if (read == 0)
            {
                break;
            }

            total += read;
            sha256.TransformBlock(buffer, 0, read, null, 0);
            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        sha256.TransformFinalBlock([], 0, 0);
        if (total != expectedSizeBytes)
        {
            target.Close();
            File.Delete(fullPath);
            throw new InvalidOperationException("Logo file size changed while storing.");
        }

        return Convert.ToHexString(sha256.Hash!).ToLowerInvariant();
    }

    private static string GetTenantLogoDirectory(DirectoryInfo root, Guid tenantId)
    {
        return Path.Combine(root.FullName, tenantId.ToString("D"), "logos");
    }

    private static string NormalizeContentType(string? contentType)
    {
        return contentType?.Split(';', 2)[0].Trim().ToLowerInvariant() ?? string.Empty;
    }

    private static bool IsSafeFileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        var trimmed = fileName.Trim();
        return string.Equals(trimmed, Path.GetFileName(trimmed), StringComparison.Ordinal)
            && !trimmed.Contains('<', StringComparison.Ordinal)
            && !trimmed.Contains('>', StringComparison.Ordinal)
            && !trimmed.Contains("${", StringComparison.Ordinal);
    }

    private string BuildLogoUrl(Guid tenantId, string storedFileName)
    {
        return $"{_options.PublicBasePath.TrimEnd('/')}/{tenantId:D}/logos/{Uri.EscapeDataString(storedFileName)}";
    }
}
